using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace SportTabolo
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (AppUpdate.TryApply(args))
                return;
            if (Has(args, "--selftest"))
            {
                Environment.Exit(SelfTest());
                return;
            }
            if (Has(args, "--nettest"))
            {
                Environment.Exit(NetTest());
                return;
            }

            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, "Спортивное табло", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new ControlForm());
        }

        static bool Has(string[] args, string name)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        static int NetTest()
        {
            ScoreServer server = null;
            ScoreClient client = null;
            try
            {
                MatchState state = new MatchState();
                state.ApplySportDefaults(SportKind.Volleyball, true);
                server = new ScoreServer();
                server.CommandReceived += delegate(string cmd)
                {
                    if (cmd == "POINT home 1")
                        state.AddPoints(true, 1);
                };
                int port = 27160;
                server.Start(port);
                client = new ScoreClient();
                string got = null;
                client.StateReceived += delegate(string body) { got = body; };
                client.Connect("127.0.0.1", port);
                System.Threading.Thread.Sleep(200);
                server.Broadcast("STATE\n" + StateCodec.Encode(state));
                System.Threading.Thread.Sleep(200);
                client.SendCommand("POINT home 1");
                System.Threading.Thread.Sleep(300);
                if (state.HomeScore != 1)
                    throw new Exception("Команда судьи не дошла до табло");
                server.Broadcast("STATE\n" + StateCodec.Encode(state));
                System.Threading.Thread.Sleep(300);
                if (got == null || got.IndexOf("HomeScore=1") < 0)
                    throw new Exception("Состояние табло не пришло на пульт");
                return 0;
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nettest-error.txt"), ex.ToString()); }
                catch { }
                return 1;
            }
            finally
            {
                try { if (client != null) client.Disconnect(); } catch { }
                try { if (server != null) server.Stop(); } catch { }
            }
        }

        static int SelfTest()
        {
            try
            {
                MatchState vb = new MatchState();
                vb.ApplySportDefaults(SportKind.Volleyball, true);
                for (int i = 0; i < 25; i++) vb.AddPoints(true, 1);
                if (vb.HomeSets != 0 || vb.HomeScore != 25 || vb.Period != 1 || !vb.VolleyballSetReady())
                    throw new Exception("Волейбол: счёт 25 сам перешёл на следующую партию");
                vb.AddPoints(true, 1);
                if (vb.HomeScore != 25 || vb.Period != 1)
                    throw new Exception("Волейбол: счёт переключился с 25 на 26");
                vb.AwardVolleyballSet(true);
                if (vb.HomeSets != 1 || vb.HomeScore != 0 || vb.Period != 2)
                    throw new Exception("Волейбол: кнопка партии не закрыла сет");

                vb.ResetMatch();
                for (int i = 0; i < 24; i++) { vb.AddPoints(true, 1); vb.AddPoints(false, 1); }
                vb.AddPoints(true, 1);
                if (vb.HomeScore != 25 || vb.AwayScore != 24 || vb.HomeSets != 0 || vb.Period != 1 || vb.VolleyballSetReady())
                    throw new Exception("Волейбол: счёт 25:24 сам перешёл на следующую партию");
                vb.AddPoints(true, 1);
                if (vb.HomeScore != 26 || vb.AwayScore != 24 || !vb.VolleyballSetReady())
                    throw new Exception("Волейбол: при 26:24 сет не остановился");
                vb.AddPoints(false, 1);
                if (vb.HomeScore != 26 || vb.AwayScore != 24 || vb.Period != 1)
                    throw new Exception("Волейбол: счёт переключился с 26:24 дальше");

                vb.ResetMatch();
                for (int i = 0; i < 24; i++) { vb.AddPoints(true, 1); vb.AddPoints(false, 1); }
                vb.AddPoints(true, 1);
                vb.AddPoints(false, 1);
                vb.AddPoints(true, 1);
                vb.AddPoints(false, 1);
                vb.AddPoints(true, 1);
                vb.AddPoints(false, 1);
                vb.AddPoints(false, 1);
                vb.AddPoints(false, 1);
                if (vb.HomeScore != 27 || vb.AwayScore != 29 || !vb.VolleyballSetReady())
                    throw new Exception("Волейбол: 27:29 не считается победой");
                vb.AddPoints(false, 1);
                if (vb.HomeScore != 27 || vb.AwayScore != 29 || vb.Period != 1)
                    throw new Exception("Волейбол: после 27:29 счёт стал 27:30");

                MatchState bk = new MatchState();
                bk.ApplySportDefaults(SportKind.Basketball, true);
                bk.AddPoints(true, 3);
                bk.AddPoints(false, 2);
                if (bk.HomeScore != 3 || bk.AwayScore != 2)
                    throw new Exception("Баскетбол: неверный счёт");
                if (bk.ClockMs != 10 * 60 * 1000)
                    throw new Exception("Баскетбол: неверная длительность четверти");
                bk.AddFoul(true, 5);
                if (!bk.AwayInBonus())
                    throw new Exception("Баскетбол: бонус не включился");

                MatchState fs = new MatchState();
                fs.ApplySportDefaults(SportKind.Futsal, true);
                fs.AddPoints(true, 1);
                fs.AddFoul(false, 5);
                if (fs.HomeScore != 1 || !fs.HomeInBonus())
                    throw new Exception("Футзал: счёт или фолы");
                if (fs.ClockMs != 20 * 60 * 1000)
                    throw new Exception("Футзал: неверная длительность тайма");

                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string logoPath = Path.Combine(dir, "tournament-logo.png");
                WritePreviewLogo(logoPath);

                MatchState showVb = new MatchState();
                showVb.ApplySportDefaults(SportKind.Volleyball, true);
                showVb.HomeName = "ХАКНУЛ";
                showVb.AwayName = "ПЕРМЬ";
                showVb.HomeShort = "ФАВОРИТ";
                showVb.AwayShort = "ИНТЕГРАЦИЯ";
                showVb.HomeScore = 12;
                showVb.AwayScore = 34;
                showVb.AwaySets = 1;
                showVb.Period = 1;
                showVb.HomeServe = false;
                showVb.Tournament = "Турнир";
                showVb.TournamentLogoPath = logoPath;
                showVb.ClockMs = 0;
                showVb.ClockRunning = false;

                bk.TournamentLogoPath = logoPath;
                fs.TournamentLogoPath = logoPath;
                showVb.HomeNumbers[0] = "7";
                showVb.HomePlayers[0] = "Иванов";
                showVb.HomeNumbers[1] = "12";
                showVb.HomePlayers[1] = "Петров";
                showVb.AwayNumbers[0] = "3";
                showVb.AwayPlayers[0] = "Сидоров";
                showVb.AwayNumbers[1] = "9";
                showVb.AwayPlayers[1] = "Смирнов";
                RenderPreview(showVb, Path.Combine(dir, "volleyball.png"));
                RenderPreview(bk, Path.Combine(dir, "basketball.png"));
                RenderPreview(fs, Path.Combine(dir, "futsal.png"));
                RenderRoster(showVb, Path.Combine(dir, "roster.png"));
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest-error.txt"), ex.ToString());
                }
                catch { }
                return 1;
            }
        }

        static void WritePreviewLogo(string path)
        {
            using (Bitmap bmp = new Bitmap(180, 180))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(210, 36, 36)))
                    g.FillEllipse(fill, 16, 16, 148, 148);
                using (Pen pen = new Pen(Color.White, 8f))
                    g.DrawEllipse(pen, 16, 16, 148, 148);
                using (Font font = new Font("Arial Black", 28f, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Pixel))
                using (SolidBrush text = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("ЛИГА", font, text, new RectangleF(16, 16, 148, 148), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        static void RenderPreview(MatchState state, string path)
        {
            using (ScoreboardControl ctl = new ScoreboardControl(state))
            {
                ctl.Size = new Size(1920, 1080);
                using (Bitmap bmp = new Bitmap(1920, 1080))
                {
                    ctl.DrawToBitmap(bmp, new Rectangle(0, 0, 1920, 1080));
                    bmp.Save(path, ImageFormat.Png);
                }
            }
        }

        static void RenderRoster(MatchState state, string path)
        {
            using (RosterBoardControl ctl = new RosterBoardControl(state))
            {
                ctl.Size = new Size(1920, 1080);
                using (Bitmap bmp = new Bitmap(1920, 1080))
                {
                    ctl.DrawToBitmap(bmp, new Rectangle(0, 0, 1920, 1080));
                    bmp.Save(path, ImageFormat.Png);
                }
            }
        }
    }
}
