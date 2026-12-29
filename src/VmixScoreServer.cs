using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace SportTabolo
{
    public sealed class VmixScoreServer
    {
        public const int DefaultPort = 27152;

        readonly Func<string> jsonProvider;
        TcpListener listener;
        Thread thread;
        volatile bool running;

        public int Port { get; private set; }
        public bool Running { get { return running; } }
        public string BindError { get; private set; }
        public bool LocalOnly { get; private set; }

        public VmixScoreServer(Func<string> jsonProvider)
        {
            this.jsonProvider = jsonProvider;
            Port = DefaultPort;
            BindError = "";
        }

        public string LocalUrl
        {
            get { return "http://127.0.0.1:" + Port.ToString() + "/vmix"; }
        }

        public string CornerUrl
        {
            get { return "http://127.0.0.1:" + Port.ToString() + "/vmix-corner"; }
        }

        public string LanUrl(string ip, string path)
        {
            return "http://" + ip + ":" + Port.ToString() + path;
        }

        public void Start(int port)
        {
            Stop();
            Port = port;
            BindError = "";
            LocalOnly = false;
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();

            running = true;
            thread = new Thread(ListenLoop);
            thread.IsBackground = true;
            thread.Start();
        }

        public void Stop()
        {
            running = false;
            if (listener != null)
            {
                try { listener.Stop(); } catch { }
                listener = null;
            }
        }

        void ListenLoop()
        {
            while (running && listener != null)
            {
                TcpClient client = null;
                try { client = listener.AcceptTcpClient(); }
                catch { break; }
                if (client == null)
                    continue;
                TcpClient accepted = client;
                ThreadPool.QueueUserWorkItem(delegate { Serve(accepted); });
            }
        }

        void Serve(TcpClient client)
        {
            try
            {
                client.ReceiveTimeout = 4000;
                client.SendTimeout = 4000;
                NetworkStream stream = client.GetStream();
                string path = ReadPath(stream);
                int status = 200;
                string type = "text/plain; charset=utf-8";
                string body = "Not found";
                if (path == "/score.json")
                {
                    type = "application/json; charset=utf-8";
                    try { body = jsonProvider(); } catch { body = "{}"; }
                }
                else if (path == "/" || path == "/vmix")
                {
                    type = "text/html; charset=utf-8";
                    body = BottomHtml();
                }
                else if (path == "/vmix-corner")
                {
                    type = "text/html; charset=utf-8";
                    body = CornerHtml();
                }
                else
                {
                    status = 404;
                }
                Write(stream, status, type, body);
            }
            catch { }
            finally
            {
                try { client.Close(); } catch { }
            }
        }

        static string ReadPath(NetworkStream stream)
        {
            MemoryStream raw = new MemoryStream();
            byte[] buf = new byte[1024];
            while (raw.Length < 8192)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0)
                    break;
                raw.Write(buf, 0, n);
                string soFar = Encoding.ASCII.GetString(raw.ToArray());
                if (soFar.IndexOf("\r\n\r\n") >= 0 || soFar.IndexOf("\n\n") >= 0)
                    break;
            }
            string header = Encoding.ASCII.GetString(raw.ToArray());
            int lineEnd = header.IndexOf('\n');
            string line = lineEnd >= 0 ? header.Substring(0, lineEnd) : header;
            line = line.Trim();
            string[] parts = line.Split(' ');
            if (parts.Length < 2)
                return "/";
            string path = parts[1];
            int q = path.IndexOf('?');
            if (q >= 0)
                path = path.Substring(0, q);
            path = path.TrimEnd('/');
            if (path.Length == 0)
                path = "/";
            return path;
        }

        static void Write(NetworkStream stream, int status, string type, string body)
        {
            byte[] data = Encoding.UTF8.GetBytes(body ?? "");
            string reason = status == 404 ? "Not Found" : "OK";
            string header =
                "HTTP/1.1 " + status.ToString() + " " + reason + "\r\n" +
                "Content-Type: " + type + "\r\n" +
                "Content-Length: " + data.Length.ToString() + "\r\n" +
                "Cache-Control: no-store\r\n" +
                "Access-Control-Allow-Origin: *\r\n" +
                "Connection: close\r\n\r\n";
            byte[] head = Encoding.ASCII.GetBytes(header);
            stream.Write(head, 0, head.Length);
            stream.Write(data, 0, data.Length);
            stream.Flush();
        }

        static string PageStart(string title)
        {
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>" + title + "</title><style>" +
                "html,body{margin:0;width:1920px;height:1080px;overflow:hidden;background:transparent;font-family:Arial,Helvetica,sans-serif;}";
        }

        static string PollScript(string paintBody)
        {
            return "<script>function paint(d){" + paintBody + "}" +
                "function tick(){var x=new XMLHttpRequest();" +
                "x.open('GET','/score.json?t='+(new Date().getTime()),true);" +
                "x.onreadystatechange=function(){if(x.readyState===4&&x.status===200){try{paint(JSON.parse(x.responseText));}catch(e){}}};" +
                "x.send();}" +
                "tick();setInterval(tick,250);</script></body></html>";
        }

        static string BottomHtml()
        {
            return PageStart("Нижний счёт") +
                ".bug{position:absolute;left:360px;right:360px;bottom:48px;height:132px;display:flex;align-items:stretch;}" +
                ".team{flex:1;display:flex;align-items:center;padding:0 22px;color:#fff;font-weight:700;font-size:42px;letter-spacing:1px;}" +
                ".home{justify-content:flex-end;text-align:right;}" +
                ".away{justify-content:flex-start;text-align:left;}" +
                ".score{min-width:280px;background:rgba(6,18,48,.88);color:#fff;display:flex;flex-direction:column;align-items:center;justify-content:center;border-top:6px solid #f0c14a;}" +
                ".digits{font-size:64px;font-weight:800;line-height:1;}" +
                ".meta{margin-top:6px;font-size:22px;color:#d6ecff;font-weight:700;}" +
                ".bar{width:14px;}" +
                "</style></head><body>" +
                "<div class=\"bug\">" +
                "<div class=\"bar\" id=\"homeBar\"></div>" +
                "<div class=\"team home\" id=\"homeName\"></div>" +
                "<div class=\"score\"><div class=\"digits\" id=\"score\">0 : 0</div><div class=\"meta\" id=\"meta\"></div></div>" +
                "<div class=\"team away\" id=\"awayName\"></div>" +
                "<div class=\"bar\" id=\"awayBar\"></div>" +
                "</div>" +
                PollScript(
                    "var home=d.homeName||'';var away=d.awayName||'';" +
                    "document.getElementById('homeName').textContent=home;" +
                    "document.getElementById('awayName').textContent=away;" +
                    "document.getElementById('score').textContent=(d.homeScore||0)+' : '+(d.awayScore||0);" +
                    "document.getElementById('meta').textContent=d.meta||'';" +
                    "document.getElementById('homeBar').style.background=d.homeColor||'#32e232';" +
                    "document.getElementById('awayBar').style.background=d.awayColor||'#3078dc';" +
                    "document.getElementById('homeName').style.background='rgba(6,18,48,.82)';" +
                    "document.getElementById('awayName').style.background='rgba(6,18,48,.82)';");
        }

        static string CornerHtml()
        {
            return PageStart("Плашка слева") +
                ".corner{position:absolute;top:36px;left:40px;width:460px;background:rgba(6,18,48,.92);border-top:5px solid #f0c14a;color:#fff;}" +
                ".crow{display:flex;align-items:stretch;height:54px;}" +
                ".cbar{width:10px;flex:0 0 10px;}" +
                ".cname{flex:1;display:flex;align-items:center;padding:0 16px;font-size:28px;font-weight:700;overflow:hidden;white-space:nowrap;text-overflow:ellipsis;}" +
                ".cscore{width:84px;display:flex;align-items:center;justify-content:center;font-size:36px;font-weight:800;background:rgba(0,0,0,.28);}" +
                ".cmeta{height:34px;display:flex;align-items:center;justify-content:center;font-size:16px;font-weight:700;color:#d6ecff;letter-spacing:.4px;}" +
                "</style></head><body>" +
                "<div class=\"corner\">" +
                "<div class=\"crow\"><div class=\"cbar\" id=\"cornerHomeBar\"></div><div class=\"cname\" id=\"cornerHomeName\"></div><div class=\"cscore\" id=\"cornerHomeScore\">0</div></div>" +
                "<div class=\"crow\"><div class=\"cbar\" id=\"cornerAwayBar\"></div><div class=\"cname\" id=\"cornerAwayName\"></div><div class=\"cscore\" id=\"cornerAwayScore\">0</div></div>" +
                "<div class=\"cmeta\" id=\"cornerMeta\"></div>" +
                "</div>" +
                PollScript(
                    "document.getElementById('cornerHomeName').textContent=d.homeName||'';" +
                    "document.getElementById('cornerAwayName').textContent=d.awayName||'';" +
                    "document.getElementById('cornerHomeScore').textContent=d.homeScore||0;" +
                    "document.getElementById('cornerAwayScore').textContent=d.awayScore||0;" +
                    "document.getElementById('cornerMeta').textContent=d.meta||'';" +
                    "document.getElementById('cornerHomeBar').style.background=d.homeColor||'#32e232';" +
                    "document.getElementById('cornerAwayBar').style.background=d.awayColor||'#3078dc';");
        }
    }
}
