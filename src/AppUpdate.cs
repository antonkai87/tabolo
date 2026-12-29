using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class UpdateInfo
    {
        public bool Ok;
        public bool HasUpdate;
        public string Message;
        public string LatestVersion;
        public string TaboloUrl;
        public string SudyaUrl;

        public UpdateInfo()
        {
            Message = "";
            LatestVersion = "";
            TaboloUrl = "";
            SudyaUrl = "";
        }
    }

    public static class AppUpdate
    {
        public static void EnableTls()
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch { }
        }

        public static string ReadRepo()
        {
            string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update-source.txt");
            string fromFile = ReadRepoFile(beside);
            if (fromFile.Length > 0)
                return fromFile;
            string saved = Path.Combine(AppSettings.DirPath(), "update-source.txt");
            return ReadRepoFile(saved);
        }

        static string ReadRepoFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return "";
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#"))
                        continue;
                    if (line.IndexOf('/') > 0)
                        return line;
                }
            }
            catch { }
            return "";
        }

        public static UpdateInfo Check()
        {
            UpdateInfo info = new UpdateInfo();
            string repo = ReadRepo();
            if (repo.Length == 0)
            {
                info.Message = "Не задан репозиторий обновлений GitHub.";
                return info;
            }

            try
            {
                EnableTls();
                string json = DownloadText("https://api.github.com/repos/" + repo + "/releases/latest");
                string tag = ReadJsonString(json, "tag_name");
                info.LatestVersion = TrimVersion(tag);
                info.TaboloUrl = FindAssetUrl(json, "Tabolo.exe");
                info.SudyaUrl = FindAssetUrl(json, "Sudya.exe");
                if (info.LatestVersion.Length == 0)
                {
                    info.Message = "На GitHub нет опубликованного обновления.";
                    return info;
                }
                info.Ok = true;
                info.HasUpdate = CompareVersions(info.LatestVersion, AppVersion.Current) > 0;
                if (info.HasUpdate)
                    info.Message = "Доступна версия " + info.LatestVersion + ".";
                else
                    info.Message = "Установлена последняя версия " + AppVersion.Current + ".";
                return info;
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                if (resp != null && (int)resp.StatusCode == 404)
                    info.Message = "На GitHub пока нет опубликованного обновления.";
                else
                    info.Message = "Не удалось проверить обновления: " + ex.Message;
                return info;
            }
            catch (Exception ex)
            {
                info.Message = "Не удалось проверить обновления: " + ex.Message;
                return info;
            }
        }

        public static string DownloadUpdate(string url, string fileName)
        {
            if (url == null || url.Length == 0)
                throw new Exception("В релизе GitHub нет файла " + fileName + ".");
            EnableTls();
            string dir = Path.Combine(Path.GetTempPath(), "SportTaboloUpdate");
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            string dest = Path.Combine(dir, fileName);
            DownloadFile(url, dest);
            return dest;
        }

        public static void StartApply(string downloadedExe, string targetExe)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = downloadedExe;
            psi.Arguments = "--apply-update " + Process.GetCurrentProcess().Id.ToString() + " \"" + targetExe + "\"";
            psi.UseShellExecute = false;
            Process.Start(psi);
        }

        public static bool TryApply(string[] args)
        {
            if (args == null || args.Length < 3)
                return false;
            if (!string.Equals(args[0], "--apply-update", StringComparison.OrdinalIgnoreCase))
                return false;

            int pid;
            if (!int.TryParse(args[1], out pid))
                return true;
            string target = args[2];
            try
            {
                try
                {
                    Process old = Process.GetProcessById(pid);
                    old.WaitForExit(60000);
                }
                catch (ArgumentException) { }

                string self = Application.ExecutablePath;
                Exception last = null;
                for (int i = 0; i < 20; i++)
                {
                    try
                    {
                        File.Copy(self, target, true);
                        last = null;
                        break;
                    }
                    catch (Exception ex)
                    {
                        last = ex;
                        Thread.Sleep(250);
                    }
                }
                if (last != null)
                    throw last;

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = target;
                psi.WorkingDirectory = Path.GetDirectoryName(target);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось установить обновление:\n" + ex.Message, "Обновление", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return true;
        }

        public static int CompareVersions(string left, string right)
        {
            int[] a = ParseVersion(left);
            int[] b = ParseVersion(right);
            for (int i = 0; i < 3; i++)
            {
                if (a[i] != b[i])
                    return a[i] > b[i] ? 1 : -1;
            }
            return 0;
        }

        static int[] ParseVersion(string value)
        {
            int[] parts = new int[3];
            string text = TrimVersion(value);
            string[] raw = text.Split('.');
            for (int i = 0; i < raw.Length && i < 3; i++)
            {
                int n;
                if (int.TryParse(raw[i], out n))
                    parts[i] = n;
            }
            return parts;
        }

        static string TrimVersion(string value)
        {
            if (value == null)
                return "";
            string text = value.Trim();
            if (text.StartsWith("v") || text.StartsWith("V"))
                text = text.Substring(1);
            return text;
        }

        static string DownloadText(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 15000;
            req.UserAgent = "SportTabolo-Updater";
            req.Accept = "application/vnd.github+json";
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }

        static void DownloadFile(string url, string dest)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 120000;
            req.ReadWriteTimeout = 120000;
            req.UserAgent = "SportTabolo-Updater";
            req.AllowAutoRedirect = true;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream input = resp.GetResponseStream())
            using (FileStream output = new FileStream(dest, FileMode.Create, FileAccess.Write))
            {
                byte[] buf = new byte[8192];
                int n;
                while ((n = input.Read(buf, 0, buf.Length)) > 0)
                    output.Write(buf, 0, n);
            }
        }

        static string FindAssetUrl(string json, string fileName)
        {
            string marker = "\"name\":\"" + fileName + "\"";
            int at = json.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                marker = "\"name\": \"" + fileName + "\"";
                at = json.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            }
            if (at < 0)
                return "";
            int urlAt = json.IndexOf("\"browser_download_url\"", at, StringComparison.OrdinalIgnoreCase);
            if (urlAt < 0)
                return "";
            return ReadJsonString(json.Substring(urlAt), "browser_download_url");
        }

        static string ReadJsonString(string json, string key)
        {
            string marker = "\"" + key + "\"";
            int at = json.IndexOf(marker, StringComparison.Ordinal);
            if (at < 0)
                return "";
            int colon = json.IndexOf(':', at + marker.Length);
            if (colon < 0)
                return "";
            int quote = json.IndexOf('"', colon + 1);
            if (quote < 0)
                return "";
            int end = quote + 1;
            StringBuilder sb = new StringBuilder();
            while (end < json.Length)
            {
                char c = json[end];
                if (c == '\\' && end + 1 < json.Length)
                {
                    sb.Append(json[end + 1]);
                    end += 2;
                    continue;
                }
                if (c == '"')
                    break;
                sb.Append(c);
                end++;
            }
            return sb.ToString();
        }
    }
}
