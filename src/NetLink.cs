using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace SportTabolo
{
    public static class NetLink
    {
        public const int DefaultPort = 27150;
        public const int DiscoverPort = 27151;
        public const string DiscoverAsk = "TABOLO_DISCOVER";
        public const string DiscoverReplyPrefix = "TABOLO|";

        public static void WriteFrame(Stream stream, string text)
        {
            if (text == null) text = "";
            byte[] data = Encoding.UTF8.GetBytes(text);
            byte[] len = BitConverter.GetBytes(data.Length);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(len);
            stream.Write(len, 0, 4);
            stream.Write(data, 0, data.Length);
            stream.Flush();
        }

        public static string ReadFrame(Stream stream)
        {
            byte[] lenBuf = ReadExact(stream, 4);
            if (lenBuf == null)
                return null;
            if (BitConverter.IsLittleEndian)
                Array.Reverse(lenBuf);
            int len = BitConverter.ToInt32(lenBuf, 0);
            if (len < 0 || len > 1024 * 1024)
                throw new IOException("Некорректный пакет");
            if (len == 0)
                return "";
            byte[] data = ReadExact(stream, len);
            if (data == null)
                return null;
            return Encoding.UTF8.GetString(data);
        }

        static byte[] ReadExact(Stream stream, int count)
        {
            byte[] buf = new byte[count];
            int got = 0;
            while (got < count)
            {
                int n = stream.Read(buf, got, count - got);
                if (n <= 0)
                    return null;
                got += n;
            }
            return buf;
        }

        public static List<string> LocalIPv4()
        {
            List<string> list = new List<string>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up)
                        continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;
                    UnicastIPAddressInformationCollection addrs = nic.GetIPProperties().UnicastAddresses;
                    foreach (UnicastIPAddressInformation addr in addrs)
                    {
                        if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            string ip = addr.Address.ToString();
                            if (!list.Contains(ip))
                                list.Add(ip);
                        }
                    }
                }
            }
            catch { }
            if (!list.Contains("127.0.0.1"))
                list.Add("127.0.0.1");
            return list;
        }
    }

    public sealed class ScoreServer
    {
        readonly object gate = new object();
        readonly List<TcpClient> clients = new List<TcpClient>();
        TcpListener listener;
        UdpClient udp;
        Thread acceptThread;
        Thread udpThread;
        volatile bool running;
        int port;

        public event Action<string> CommandReceived;
        public event Action ClientsChanged;

        public int Port { get { return port; } }
        public bool Running { get { return running; } }

        public int ClientCount
        {
            get
            {
                lock (gate) return clients.Count;
            }
        }

        public void Start(int listenPort)
        {
            Stop();
            port = listenPort;
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            running = true;
            acceptThread = new Thread(AcceptLoop);
            acceptThread.IsBackground = true;
            acceptThread.Start();
            try
            {
                udp = new UdpClient(NetLink.DiscoverPort);
                udp.EnableBroadcast = true;
                udpThread = new Thread(DiscoverLoop);
                udpThread.IsBackground = true;
                udpThread.Start();
            }
            catch
            {
                udp = null;
            }
        }

        public void Stop()
        {
            running = false;
            try { if (listener != null) listener.Stop(); } catch { }
            try { if (udp != null) udp.Close(); } catch { }
            listener = null;
            udp = null;
            lock (gate)
            {
                for (int i = 0; i < clients.Count; i++)
                {
                    try { clients[i].Close(); } catch { }
                }
                clients.Clear();
            }
        }

        public void Broadcast(string text)
        {
            List<TcpClient> snapshot;
            lock (gate)
                snapshot = new List<TcpClient>(clients);
            List<TcpClient> dead = new List<TcpClient>();
            for (int i = 0; i < snapshot.Count; i++)
            {
                TcpClient client = snapshot[i];
                try
                {
                    if (!client.Connected)
                    {
                        dead.Add(client);
                        continue;
                    }
                    NetLink.WriteFrame(client.GetStream(), text);
                }
                catch
                {
                    dead.Add(client);
                }
            }
            if (dead.Count > 0)
            {
                lock (gate)
                {
                    for (int i = 0; i < dead.Count; i++)
                    {
                        clients.Remove(dead[i]);
                        try { dead[i].Close(); } catch { }
                    }
                }
                RaiseClients();
            }
        }

        void AcceptLoop()
        {
            while (running)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    client.NoDelay = true;
                    lock (gate) clients.Add(client);
                    RaiseClients();
                    Thread t = new Thread(ClientLoop);
                    t.IsBackground = true;
                    t.Start(client);
                }
                catch
                {
                    if (!running) return;
                }
            }
        }

        void ClientLoop(object obj)
        {
            TcpClient client = (TcpClient)obj;
            try
            {
                NetworkStream stream = client.GetStream();
                while (running && client.Connected)
                {
                    string msg = NetLink.ReadFrame(stream);
                    if (msg == null)
                        break;
                    if (msg.StartsWith("CMD "))
                    {
                        Action<string> handler = CommandReceived;
                        if (handler != null)
                            handler(msg.Substring(4));
                    }
                }
            }
            catch { }
            lock (gate)
            {
                clients.Remove(client);
                try { client.Close(); } catch { }
            }
            RaiseClients();
        }

        void DiscoverLoop()
        {
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
            while (running && udp != null)
            {
                try
                {
                    byte[] data = udp.Receive(ref remote);
                    string text = Encoding.UTF8.GetString(data);
                    if (text != null && text.Trim() == NetLink.DiscoverAsk)
                    {
                        string reply = NetLink.DiscoverReplyPrefix + port.ToString() + "|" + Environment.MachineName;
                        byte[] outBytes = Encoding.UTF8.GetBytes(reply);
                        udp.Send(outBytes, outBytes.Length, remote);
                    }
                }
                catch
                {
                    if (!running) return;
                }
            }
        }

        void RaiseClients()
        {
            Action handler = ClientsChanged;
            if (handler != null)
                handler();
        }
    }

    public sealed class ScoreClient
    {
        TcpClient client;
        Thread readThread;
        volatile bool running;

        public event Action<string> StateReceived;
        public event Action Disconnected;

        public bool Connected
        {
            get { return client != null && client.Connected && running; }
        }

        public void Connect(string host, int port)
        {
            Disconnect();
            client = new TcpClient();
            client.NoDelay = true;
            client.Connect(host, port);
            running = true;
            readThread = new Thread(ReadLoop);
            readThread.IsBackground = true;
            readThread.Start();
        }

        public void SendCommand(string command)
        {
            if (!Connected)
                throw new InvalidOperationException("Нет связи с табло");
            NetLink.WriteFrame(client.GetStream(), "CMD " + command);
        }

        public void Disconnect()
        {
            running = false;
            try { if (client != null) client.Close(); } catch { }
            client = null;
        }

        void ReadLoop()
        {
            try
            {
                NetworkStream stream = client.GetStream();
                while (running)
                {
                    string msg = NetLink.ReadFrame(stream);
                    if (msg == null)
                        break;
                    if (msg.StartsWith("STATE\n") || msg.StartsWith("STATE\r\n"))
                    {
                        string body = msg.Substring(msg.IndexOf('\n') + 1);
                        Action<string> handler = StateReceived;
                        if (handler != null)
                            handler(body);
                    }
                }
            }
            catch { }
            running = false;
            Action gone = Disconnected;
            if (gone != null)
                gone();
        }

        public static List<string> Discover(int timeoutMs)
        {
            List<string> found = new List<string>();
            UdpClient udp = null;
            try
            {
                udp = new UdpClient();
                udp.EnableBroadcast = true;
                udp.Client.ReceiveTimeout = timeoutMs;
                byte[] ask = Encoding.UTF8.GetBytes(NetLink.DiscoverAsk);
                udp.Send(ask, ask.Length, new IPEndPoint(IPAddress.Broadcast, NetLink.DiscoverPort));
                DateTime until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                while (DateTime.UtcNow < until)
                {
                    try
                    {
                        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = udp.Receive(ref remote);
                        string text = Encoding.UTF8.GetString(data);
                        if (text != null && text.StartsWith(NetLink.DiscoverReplyPrefix))
                        {
                            string item = remote.Address + "|" + text.Substring(NetLink.DiscoverReplyPrefix.Length);
                            if (!found.Contains(item))
                                found.Add(item);
                        }
                    }
                    catch (SocketException)
                    {
                        break;
                    }
                }
            }
            catch { }
            finally
            {
                try { if (udp != null) udp.Close(); } catch { }
            }
            return found;
        }
    }
}
