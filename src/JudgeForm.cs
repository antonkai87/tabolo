using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class JudgeForm : Form
    {
        readonly MatchState state;
        readonly ScoreClient client;
        bool uiBusy;
        bool setOfferOpen;
        bool setOfferShown;

        TextBox txtIp;
        TextBox txtPort;
        Label lblConn;
        Label lblSport;
        Label lblHomeName;
        Label lblAwayName;
        Label lblHomeScore;
        Label lblAwayScore;
        Label lblMid;
        Label lblClock;
        Label lblShot;
        Label lblStatus;
        Button btnConnect;
        Button btnClock;
        Button btnP2H;
        Button btnP3H;
        Button btnP2A;
        Button btnP3A;
        Button btnPointH;
        Button btnPointA;
        Button btnMinusH;
        Button btnMinusA;
        Button btnNext;
        Button btnUndo;
        Button btnSwapVb;
        Button btnHornVb;
        Button btnNewVb;
        Button btnSubMinusH;
        Button btnSubMinusA;
        Label lblTimeouts;
        Panel pnlScore;
        Panel pnlClock;
        Button btnServeH;
        Button btnServeA;
        Button btnTimeH;
        Button btnTimeA;
        Button btnTimeHBack;
        Button btnTimeABack;
        Button btnSetH;
        Button btnSetA;
        Button btnSubH;
        Button btnSubA;
        Button btnTimeHBk;
        Button btnTimeABk;
        Button btnTimeHBkBack;
        Button btnTimeABkBack;
        Button btnTimeHFs;
        Button btnTimeAFs;
        Button btnTimeHFsBack;
        Button btnTimeAFsBack;
        Button btnShot24;
        Button btnShot14;
        Panel pnlVolley;
        Panel pnlBasket;
        Panel pnlFutsal;
        Label lblServe;
        Label lblHomeTo;
        Label lblAwayTo;
        Label lblHomeFoulsBk;
        Label lblAwayFoulsBk;
        Label lblHomeToBk;
        Label lblAwayToBk;
        Label lblHomeFoulsFs;
        Label lblAwayFoulsFs;
        Label lblHomeToFs;
        Label lblAwayToFs;
        NumericUpDown numClockMin;
        NumericUpDown numClockSec;
        Panel pnlPlay;

        static readonly Color Bg = Color.FromArgb(16, 19, 26);
        static readonly Color Card = Color.FromArgb(28, 34, 46);
        static readonly Color CardAlt = Color.FromArgb(36, 43, 58);
        static readonly Color TextMain = Color.FromArgb(236, 239, 245);
        static readonly Color TextDim = Color.FromArgb(156, 166, 184);
        static readonly Color Accent = Color.FromArgb(232, 184, 74);
        static readonly Color Good = Color.FromArgb(46, 160, 98);
        static readonly Color Danger = Color.FromArgb(196, 64, 64);

        public JudgeForm()
        {
            state = new MatchState();
            client = new ScoreClient();
            client.StateReceived += OnState;
            client.Disconnected += OnGone;

            Text = "Судейский пульт";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1280, 860);
            Size = new Size(1360, 920);
            BackColor = Bg;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 10f);
            KeyPreview = true;
            BuildUi();
            LoadLastAddress();
            SetPlayEnabled(false);
            RefreshUi();
            KeyDown += OnHotkey;
            Shown += delegate { LayoutPlay(); TryConnect(false); };
            Resize += delegate { LayoutPlay(); };
            FormClosing += delegate { client.Disconnect(); SaveLastAddress(); };
        }

        void BuildUi()
        {
            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 86;
            top.BackColor = Bg;
            Label title = MakeLabel("СУДЕЙСКИЙ ПУЛЬТ", 20f, FontStyle.Bold, Accent);
            title.Location = new Point(16, 8);
            title.AutoSize = true;
            top.Controls.Add(title);

            top.Controls.Add(MakeCaption("IP табло", 16, 42));
            txtIp = MakeText(16, 58, 180, "127.0.0.1");
            top.Controls.Add(txtIp);
            top.Controls.Add(MakeCaption("Порт", 206, 42));
            txtPort = MakeText(206, 58, 70, "27150");
            top.Controls.Add(txtPort);
            btnConnect = MakeButton("Подключиться", 288, 54, 140, 32, Good);
            btnConnect.Click += delegate { ToggleConnect(); };
            top.Controls.Add(btnConnect);
            Button btnFind = MakeButton("Найти в сети", 436, 54, 120, 32, CardAlt);
            btnFind.Click += delegate { FindBoards(); };
            top.Controls.Add(btnFind);
            lblConn = MakeLabel("Нет связи", 10f, FontStyle.Bold, TextDim);
            lblConn.Location = new Point(570, 60);
            lblConn.AutoSize = true;
            top.Controls.Add(lblConn);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 36;
            bottom.BackColor = Color.FromArgb(12, 14, 20);
            lblStatus = MakeLabel("Укажите IP компьютера с табло", 9.5f, FontStyle.Regular, TextDim);
            lblStatus.Location = new Point(16, 8);
            lblStatus.AutoSize = true;
            bottom.Controls.Add(lblStatus);

            pnlPlay = new Panel();
            pnlPlay.Dock = DockStyle.Fill;
            pnlPlay.BackColor = Bg;
            pnlPlay.Padding = new Padding(12);

            pnlScore = MakeCard(12, 12, 1330, 210);
            Panel score = pnlScore;
            score.Resize += delegate { LayoutScore(); };
            lblSport = MakeLabel("ВОЛЕЙБОЛ", 12f, FontStyle.Bold, Accent);
            lblSport.Location = new Point(16, 10);
            lblSport.AutoSize = true;
            score.Controls.Add(lblSport);

            lblHomeName = MakeLabel("Хозяева", 14f, FontStyle.Bold, TextMain);
            lblHomeName.Location = new Point(16, 40);
            lblHomeName.Size = new Size(300, 28);
            lblAwayName = MakeLabel("Гости", 14f, FontStyle.Bold, TextMain);
            lblAwayName.Location = new Point(1010, 40);
            lblAwayName.Size = new Size(300, 28);
            lblAwayName.TextAlign = ContentAlignment.MiddleRight;
            score.Controls.Add(lblHomeName);
            score.Controls.Add(lblAwayName);

            lblHomeScore = MakeLabel("0", 42f, FontStyle.Bold, TextMain);
            lblHomeScore.Location = new Point(16, 70);
            lblHomeScore.Size = new Size(220, 64);
            lblAwayScore = MakeLabel("0", 42f, FontStyle.Bold, TextMain);
            lblAwayScore.Location = new Point(1090, 70);
            lblAwayScore.Size = new Size(220, 64);
            lblAwayScore.TextAlign = ContentAlignment.MiddleRight;
            score.Controls.Add(lblHomeScore);
            score.Controls.Add(lblAwayScore);

            lblMid = MakeLabel("СЕТ 1", 12f, FontStyle.Bold, Accent);
            lblMid.Location = new Point(400, 48);
            lblMid.Size = new Size(260, 24);
            lblMid.TextAlign = ContentAlignment.MiddleCenter;
            lblClock = MakeLabel("00:00", 28f, FontStyle.Bold, TextMain);
            lblClock.Location = new Point(400, 74);
            lblClock.Size = new Size(260, 44);
            lblClock.TextAlign = ContentAlignment.MiddleCenter;
            lblShot = MakeLabel("", 16f, FontStyle.Bold, Color.FromArgb(120, 220, 255));
            lblShot.Location = new Point(400, 118);
            lblShot.Size = new Size(260, 28);
            lblShot.TextAlign = ContentAlignment.MiddleCenter;
            score.Controls.Add(lblMid);
            score.Controls.Add(lblClock);
            score.Controls.Add(lblShot);

            btnPointH = MakeButton("+1", 16, 150, 190, 44, Good);
            btnPointA = MakeButton("+1", 1124, 150, 190, 44, Good);
            btnPointH.Click += delegate { TryAddPoint(true); };
            btnPointA.Click += delegate { TryAddPoint(false); };
            score.Controls.Add(btnPointH);
            score.Controls.Add(btnPointA);
            btnP2H = MakeButton("+2", 212, 150, 60, 44, CardAlt);
            btnP3H = MakeButton("+3", 276, 150, 60, 44, CardAlt);
            btnP2A = MakeButton("+2", 1058, 150, 60, 44, CardAlt);
            btnP3A = MakeButton("+3", 994, 150, 60, 44, CardAlt);
            btnP2H.Click += delegate { Send("POINT home 2"); };
            btnP3H.Click += delegate { Send("POINT home 3"); };
            btnP2A.Click += delegate { Send("POINT away 2"); };
            btnP3A.Click += delegate { Send("POINT away 3"); };
            score.Controls.Add(btnP2H);
            score.Controls.Add(btnP3H);
            score.Controls.Add(btnP2A);
            score.Controls.Add(btnP3A);
            btnMinusH = MakeButton("−1", 340, 150, 56, 44, Danger);
            btnMinusA = MakeButton("−1", 938, 150, 56, 44, Danger);
            btnMinusH.Click += delegate { Send("POINT home -1"); };
            btnMinusA.Click += delegate { Send("POINT away -1"); };
            score.Controls.Add(btnMinusH);
            score.Controls.Add(btnMinusA);
            pnlPlay.Controls.Add(score);

            pnlClock = MakeCard(12, 234, 1330, 90);
            Panel clock = pnlClock;
            clock.Resize += delegate { LayoutClock(); };
            btnClock = MakeButton("Старт", 16, 24, 120, 44, Good);
            Button btnReset = MakeButton("Сброс", 146, 24, 100, 44, CardAlt);
            btnClock.Click += delegate { Send("CLOCK toggle"); };
            btnReset.Click += delegate { Send("CLOCK reset"); };
            clock.Controls.Add(btnClock);
            clock.Controls.Add(btnReset);
            clock.Controls.Add(MakeCaption("Мин", 270, 16));
            clock.Controls.Add(MakeCaption("Сек", 340, 16));
            numClockMin = MakeNum(270, 38, 60, 0, 90, 0);
            numClockSec = MakeNum(340, 38, 60, 0, 59, 0);
            clock.Controls.Add(numClockMin);
            clock.Controls.Add(numClockSec);
            Button btnSet = MakeButton("Задать время", 414, 32, 130, 36, CardAlt);
            btnSet.Click += delegate
            {
                int ms = ((int)numClockMin.Value * 60 + (int)numClockSec.Value) * 1000;
                Send("CLOCK set " + ms.ToString());
            };
            clock.Controls.Add(btnSet);
            btnShot24 = MakeButton("Атака 24", 560, 32, 100, 36, CardAlt);
            btnShot14 = MakeButton("Атака 14", 668, 32, 100, 36, CardAlt);
            btnShot24.Click += delegate { Send("SHOT 24000"); };
            btnShot14.Click += delegate { Send("SHOT 14000"); };
            clock.Controls.Add(btnShot24);
            clock.Controls.Add(btnShot14);
            btnNext = MakeButton("Следующий период", 1054, 24, 170, 44, CardAlt);
            btnUndo = MakeButton("Отмена", 1234, 24, 90, 44, CardAlt);
            btnNext.Click += delegate { Send("NEXT"); };
            btnUndo.Click += delegate { Send("UNDO"); };
            clock.Controls.Add(btnNext);
            clock.Controls.Add(btnUndo);
            pnlPlay.Controls.Add(clock);

            pnlVolley = MakeCard(12, 336, 1330, 250);
            pnlVolley.Resize += delegate { LayoutVolley(); };
            BuildVolley(pnlVolley);
            pnlBasket = MakeCard(12, 336, 1330, 250);
            pnlBasket.Resize += delegate { LayoutBasket(); };
            BuildBasket(pnlBasket);
            pnlFutsal = MakeCard(12, 336, 1330, 250);
            pnlFutsal.Resize += delegate { LayoutFutsal(); };
            BuildFutsal(pnlFutsal);
            pnlPlay.Controls.Add(pnlFutsal);
            pnlPlay.Controls.Add(pnlBasket);
            pnlPlay.Controls.Add(pnlVolley);
            MoveTeamActionsToScore();
            ShowTeamActions();

            Controls.Add(pnlPlay);
            Controls.Add(bottom);
            Controls.Add(top);
            LayoutPlay();
        }

        void BuildVolley(Panel p)
        {
            p.Controls.Add(MakeCaption("Волейбол", 16, 12));
            lblServe = MakeLabel("Подача: хозяева", 12f, FontStyle.Bold, Accent);
            lblServe.Location = new Point(16, 36);
            lblServe.AutoSize = true;
            p.Controls.Add(lblServe);
            btnServeH = MakeButton("Подача", 16, 70, 190, 40, CardAlt);
            btnServeA = MakeButton("Подача", 212, 70, 190, 40, CardAlt);
            btnServeH.Click += delegate { Send("SERVE home"); };
            btnServeA.Click += delegate { Send("SERVE away"); };
            p.Controls.Add(btnServeH);
            p.Controls.Add(btnServeA);
            lblTimeouts = MakeCaption("Тайм-ауты", 410, 36);
            p.Controls.Add(lblTimeouts);
            lblHomeTo = MakeLabel("Тайм-ауты 2", 16f, FontStyle.Bold, TextMain);
            lblHomeTo.Location = new Point(410, 58);
            lblHomeTo.AutoSize = true;
            lblAwayTo = MakeLabel("Тайм-ауты 2", 16f, FontStyle.Bold, TextMain);
            lblAwayTo.Location = new Point(462, 58);
            lblAwayTo.AutoSize = true;
            p.Controls.Add(lblHomeTo);
            p.Controls.Add(lblAwayTo);
            btnTimeH = MakeButton("Тайм-аут", 520, 54, 250, 40, CardAlt);
            btnTimeA = MakeButton("Тайм-аут", 778, 54, 250, 40, CardAlt);
            btnTimeH.Click += delegate { Send("TIMEOUT home"); };
            btnTimeA.Click += delegate { Send("TIMEOUT away"); };
            p.Controls.Add(btnTimeH);
            p.Controls.Add(btnTimeA);
            btnTimeHBack = MakeButton("Вернуть", 520, 98, 250, 26, CardAlt);
            btnTimeABack = MakeButton("Вернуть", 778, 98, 250, 26, CardAlt);
            btnTimeHBack.Click += delegate { Send("TIMEOUT home back"); };
            btnTimeABack.Click += delegate { Send("TIMEOUT away back"); };
            p.Controls.Add(btnTimeHBack);
            p.Controls.Add(btnTimeABack);
            btnSetH = MakeButton("Партия", 16, 126, 190, 36, CardAlt);
            btnSetA = MakeButton("Партия", 212, 126, 190, 36, CardAlt);
            btnSetH.Click += delegate { Send("SETS home 1"); };
            btnSetA.Click += delegate { Send("SETS away 1"); };
            p.Controls.Add(btnSetH);
            p.Controls.Add(btnSetA);
            btnSwapVb = MakeButton("Сменить стороны", 416, 126, 160, 36, CardAlt);
            btnSwapVb.Click += delegate { Send("SWAP"); };
            p.Controls.Add(btnSwapVb);
            btnHornVb = MakeButton("Сирена", 572, 126, 120, 36, CardAlt);
            btnHornVb.Click += delegate { Send("HORN"); };
            p.Controls.Add(btnHornVb);
            btnSubH = MakeButton("Замена +", 860, 126, 220, 36, CardAlt);
            btnSubA = MakeButton("Замена +", 1090, 126, 220, 36, CardAlt);
            btnSubH.Click += delegate { Send("SUB home 1"); };
            btnSubA.Click += delegate { Send("SUB away 1"); };
            p.Controls.Add(btnSubH);
            p.Controls.Add(btnSubA);
            btnSubMinusH = MakeButton("−", 860, 166, 72, 28, CardAlt);
            btnSubMinusA = MakeButton("−", 1090, 166, 72, 28, CardAlt);
            btnSubMinusH.Click += delegate { Send("SUB home -1"); };
            btnSubMinusA.Click += delegate { Send("SUB away -1"); };
            p.Controls.Add(btnSubMinusH);
            p.Controls.Add(btnSubMinusA);
            btnNewVb = MakeButton("Новый матч", 380, 166, 160, 28, Accent);
            btnNewVb.Click += delegate { StartNewMatch(); };
            p.Controls.Add(btnNewVb);
        }

        void BuildBasket(Panel p)
        {
            p.Controls.Add(MakeCaption("Баскетбол", 16, 12));
            p.Controls.Add(MakeCaption("Фолы хозяев", 16, 40));
            lblHomeFoulsBk = MakeLabel("0", 18f, FontStyle.Bold, TextMain);
            lblHomeFoulsBk.Location = new Point(16, 62);
            lblHomeFoulsBk.AutoSize = true;
            p.Controls.Add(lblHomeFoulsBk);
            Button fhp = MakeButton("+", 56, 60, 40, 32, CardAlt);
            Button fhm = MakeButton("−", 102, 60, 40, 32, CardAlt);
            fhp.Click += delegate { Send("FOUL home 1"); };
            fhm.Click += delegate { Send("FOUL home -1"); };
            p.Controls.Add(fhp);
            p.Controls.Add(fhm);
            p.Controls.Add(MakeCaption("Фолы гостей", 170, 40));
            lblAwayFoulsBk = MakeLabel("0", 18f, FontStyle.Bold, TextMain);
            lblAwayFoulsBk.Location = new Point(170, 62);
            lblAwayFoulsBk.AutoSize = true;
            p.Controls.Add(lblAwayFoulsBk);
            Button fap = MakeButton("+", 210, 60, 40, 32, CardAlt);
            Button fam = MakeButton("−", 256, 60, 40, 32, CardAlt);
            fap.Click += delegate { Send("FOUL away 1"); };
            fam.Click += delegate { Send("FOUL away -1"); };
            p.Controls.Add(fap);
            p.Controls.Add(fam);
            lblHomeToBk = MakeLabel("Тайм-ауты 2", 12f, FontStyle.Bold, TextMain);
            lblHomeToBk.Location = new Point(330, 64);
            lblHomeToBk.AutoSize = true;
            lblAwayToBk = MakeLabel("Тайм-ауты 2", 12f, FontStyle.Bold, TextMain);
            lblAwayToBk.Location = new Point(380, 64);
            lblAwayToBk.AutoSize = true;
            p.Controls.Add(lblHomeToBk);
            p.Controls.Add(lblAwayToBk);
            btnTimeHBk = MakeButton("Т/а", 430, 56, 210, 36, CardAlt);
            btnTimeABk = MakeButton("Т/а", 646, 56, 210, 36, CardAlt);
            btnTimeHBk.Click += delegate { Send("TIMEOUT home"); };
            btnTimeABk.Click += delegate { Send("TIMEOUT away"); };
            p.Controls.Add(btnTimeHBk);
            p.Controls.Add(btnTimeABk);
            btnTimeHBkBack = MakeButton("Вернуть", 862, 56, 210, 36, CardAlt);
            btnTimeABkBack = MakeButton("Вернуть", 1078, 56, 210, 36, CardAlt);
            btnTimeHBkBack.Click += delegate { Send("TIMEOUT home back"); };
            btnTimeABkBack.Click += delegate { Send("TIMEOUT away back"); };
            p.Controls.Add(btnTimeHBkBack);
            p.Controls.Add(btnTimeABkBack);
            Button poss = MakeButton("Сменить владение", 16, 116, 170, 36, CardAlt);
            poss.Click += delegate { Send("POSS"); };
            p.Controls.Add(poss);
            Button swap = MakeButton("Сменить стороны", 200, 116, 160, 36, CardAlt);
            swap.Click += delegate { Send("SWAP"); };
            p.Controls.Add(swap);
            Button horn = MakeButton("Сирена", 376, 116, 120, 36, CardAlt);
            horn.Click += delegate { Send("HORN"); };
            p.Controls.Add(horn);
            Button newMatch = MakeButton("Новый матч", 510, 116, 140, 36, Accent);
            newMatch.Click += delegate { StartNewMatch(); };
            p.Controls.Add(newMatch);
        }

        void BuildFutsal(Panel p)
        {
            p.Controls.Add(MakeCaption("Футзал", 16, 12));
            p.Controls.Add(MakeCaption("Фолы хозяев", 16, 40));
            lblHomeFoulsFs = MakeLabel("0", 18f, FontStyle.Bold, TextMain);
            lblHomeFoulsFs.Location = new Point(16, 62);
            lblHomeFoulsFs.AutoSize = true;
            p.Controls.Add(lblHomeFoulsFs);
            Button fhp = MakeButton("+ фол", 56, 60, 80, 32, CardAlt);
            Button fhm = MakeButton("−", 142, 60, 40, 32, CardAlt);
            fhp.Click += delegate { Send("FOUL home 1"); };
            fhm.Click += delegate { Send("FOUL home -1"); };
            p.Controls.Add(fhp);
            p.Controls.Add(fhm);
            p.Controls.Add(MakeCaption("Фолы гостей", 210, 40));
            lblAwayFoulsFs = MakeLabel("0", 18f, FontStyle.Bold, TextMain);
            lblAwayFoulsFs.Location = new Point(210, 62);
            lblAwayFoulsFs.AutoSize = true;
            p.Controls.Add(lblAwayFoulsFs);
            Button fap = MakeButton("+ фол", 250, 60, 80, 32, CardAlt);
            Button fam = MakeButton("−", 336, 60, 40, 32, CardAlt);
            fap.Click += delegate { Send("FOUL away 1"); };
            fam.Click += delegate { Send("FOUL away -1"); };
            p.Controls.Add(fap);
            p.Controls.Add(fam);
            lblHomeToFs = MakeLabel("Тайм-ауты 1", 12f, FontStyle.Bold, TextMain);
            lblHomeToFs.Location = new Point(410, 64);
            lblHomeToFs.AutoSize = true;
            lblAwayToFs = MakeLabel("Тайм-ауты 1", 12f, FontStyle.Bold, TextMain);
            lblAwayToFs.Location = new Point(460, 64);
            lblAwayToFs.AutoSize = true;
            p.Controls.Add(lblHomeToFs);
            p.Controls.Add(lblAwayToFs);
            btnTimeHFs = MakeButton("Т/а", 500, 56, 200, 36, CardAlt);
            btnTimeAFs = MakeButton("Т/а", 706, 56, 200, 36, CardAlt);
            btnTimeHFs.Click += delegate { Send("TIMEOUT home"); };
            btnTimeAFs.Click += delegate { Send("TIMEOUT away"); };
            p.Controls.Add(btnTimeHFs);
            p.Controls.Add(btnTimeAFs);
            btnTimeHFsBack = MakeButton("Вернуть", 912, 56, 200, 36, CardAlt);
            btnTimeAFsBack = MakeButton("Вернуть", 1118, 56, 200, 36, CardAlt);
            btnTimeHFsBack.Click += delegate { Send("TIMEOUT home back"); };
            btnTimeAFsBack.Click += delegate { Send("TIMEOUT away back"); };
            p.Controls.Add(btnTimeHFsBack);
            p.Controls.Add(btnTimeAFsBack);
            Button swap = MakeButton("Сменить стороны", 16, 116, 160, 36, CardAlt);
            swap.Click += delegate { Send("SWAP"); };
            p.Controls.Add(swap);
            Button horn = MakeButton("Сирена", 190, 116, 120, 36, CardAlt);
            horn.Click += delegate { Send("HORN"); };
            p.Controls.Add(horn);
            Button newMatch = MakeButton("Новый матч", 326, 116, 140, 36, Accent);
            newMatch.Click += delegate { StartNewMatch(); };
            p.Controls.Add(newMatch);
        }

        void ToggleConnect()
        {
            if (client.Connected)
            {
                client.Disconnect();
                SetConnectedUi(false, "Отключено");
                return;
            }
            TryConnect(true);
        }

        void TryConnect(bool showError)
        {
            int port;
            if (!int.TryParse(txtPort.Text.Trim(), out port))
            {
                if (showError)
                    MessageBox.Show(this, "Неверный порт.", "Судейский пульт", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                client.Connect(txtIp.Text.Trim(), port);
                SaveLastAddress();
                SetConnectedUi(true, "Связь с " + txtIp.Text.Trim());
                lblStatus.Text = "Подключено. Управление матчем активно.";
                CheckJudgeUpdate();
            }
            catch (Exception ex)
            {
                SetConnectedUi(false, "Нет связи");
                lblStatus.Text = "Нет связи с табло. Кнопки включатся после подключения.";
                if (showError)
                    MessageBox.Show(this, "Не удалось подключиться:\n" + ex.Message, "Судейский пульт", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void CheckJudgeUpdate()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo info = AppUpdate.Check();
                if (!info.Ok || !info.HasUpdate || info.SudyaUrl.Length == 0)
                    return;
                try
                {
                    BeginInvoke(new Action(delegate { OfferJudgeUpdate(info); }));
                }
                catch { }
            });
        }

        void OfferJudgeUpdate(UpdateInfo info)
        {
            if (!Visible)
                return;
            DialogResult answer = MessageBox.Show(this, "Доступна новая версия судейского пульта " + info.LatestVersion + ".\nОбновить сейчас?", "Обновление", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;
            lblStatus.Text = "Скачиваю обновление...";
            string url = info.SudyaUrl;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string error = "";
                string downloaded = "";
                try
                {
                    downloaded = AppUpdate.DownloadUpdate(url, "Sudya.exe");
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                try
                {
                    BeginInvoke(new Action(delegate { FinishJudgeDownload(downloaded, error); }));
                }
                catch { }
            });
        }

        void FinishJudgeDownload(string downloaded, string error)
        {
            if (error.Length > 0)
            {
                lblStatus.Text = "Подключено. Управление матчем активно.";
                MessageBox.Show(this, "Не удалось скачать обновление:\n" + error, "Обновление", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                string target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sudya.exe");
                AppUpdate.StartApply(downloaded, target);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось запустить установку обновления:\n" + ex.Message, "Обновление", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void StartNewMatch()
        {
            DialogResult r = MessageBox.Show(this, "Обнулить счёт, периоды и таймер?", "Новый матч", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r == DialogResult.Yes)
                Send("NEW");
        }

        void FindBoards()
        {
            lblStatus.Text = "Поиск табло в сети...";
            Application.DoEvents();
            var found = ScoreClient.Discover(1200);
            if (found.Count == 0)
            {
                lblStatus.Text = "Табло в сети не найдено. Введите IP вручную.";
                return;
            }
            string[] parts = found[0].Split('|');
            txtIp.Text = parts[0];
            if (parts.Length > 1)
                txtPort.Text = parts[1];
            lblStatus.Text = "Найдено табло: " + parts[0] + (found.Count > 1 ? " и ещё " + (found.Count - 1).ToString() : "");
        }

        void Send(string command)
        {
            try
            {
                client.SendCommand(command);
            }
            catch (Exception ex)
            {
                lblStatus.Text = ex.Message;
                SetConnectedUi(false, "Нет связи");
            }
        }

        void OnState(string body)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    StateCodec.Decode(state, body);
                    RefreshUi();
                }));
            }
            catch { }
        }

        void OnGone()
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    SetConnectedUi(false, "Связь потеряна");
                    lblStatus.Text = "Связь с табло потеряна";
                }));
            }
            catch { }
        }

        void SetConnectedUi(bool on, string text)
        {
            lblConn.Text = text;
            lblConn.ForeColor = on ? Good : TextDim;
            btnConnect.Text = on ? "Отключиться" : "Подключиться";
            btnConnect.BackColor = on ? Danger : Good;
            SetPlayEnabled(on);
        }

        void SetPlayEnabled(bool on)
        {
            pnlPlay.Enabled = on;
            PaintButtons(pnlPlay, on);
            if (!on)
                lblStatus.Text = "Нет связи с табло. Кнопки включатся после подключения.";
        }

        void PaintButtons(Control parent, bool on)
        {
            foreach (Control child in parent.Controls)
            {
                Button b = child as Button;
                if (b != null)
                {
                    if (b.Tag == null)
                        b.Tag = b.BackColor;
                    if (on)
                        b.BackColor = (Color)b.Tag;
                    else
                        b.BackColor = Color.FromArgb(48, 54, 68);
                }
                if (child.HasChildren)
                    PaintButtons(child, on);
            }
        }

        void RefreshTeamButtons()
        {
            string home = TeamButtonName(state.HomeName, "Хозяева");
            string away = TeamButtonName(state.AwayName, "Гости");
            SetTeamButton(btnPointH, "+1 " + home);
            SetTeamButton(btnPointA, "+1 " + away);
            SetTeamButton(btnServeH, "Подача " + home);
            SetTeamButton(btnServeA, "Подача " + away);
            SetTeamButton(btnTimeH, "Тайм-аут " + home);
            SetTeamButton(btnTimeA, "Тайм-аут " + away);
            SetTeamButton(btnTimeHBack, "Вернуть " + home);
            SetTeamButton(btnTimeABack, "Вернуть " + away);
            SetTeamButton(btnSetH, "Партия " + home);
            SetTeamButton(btnSetA, "Партия " + away);
            SetTeamButton(btnSubH, "Замена " + home + " +");
            SetTeamButton(btnSubA, "Замена " + away + " +");
            SetTeamButton(btnTimeHBk, "Т/а " + home);
            SetTeamButton(btnTimeABk, "Т/а " + away);
            SetTeamButton(btnTimeHBkBack, "Вернуть " + home);
            SetTeamButton(btnTimeABkBack, "Вернуть " + away);
            SetTeamButton(btnTimeHFs, "Т/а " + home);
            SetTeamButton(btnTimeAFs, "Т/а " + away);
            SetTeamButton(btnTimeHFsBack, "Вернуть " + home);
            SetTeamButton(btnTimeAFsBack, "Вернуть " + away);
        }

        static string TeamButtonName(string name, string fallback)
        {
            if (name == null)
                return fallback;
            string trim = name.Trim();
            return trim.Length == 0 ? fallback : trim;
        }

        static void SetTeamButton(Button button, string text)
        {
            if (button == null)
                return;
            button.Text = text;
            button.AutoEllipsis = true;
        }

        void RefreshUi()
        {
            uiBusy = true;
            lblSport.Text = state.SportTitle() + "  ·  " + state.PeriodTitle();
            lblHomeName.Text = state.HomeName;
            lblAwayName.Text = state.AwayName;
            RefreshTeamButtons();
            lblHomeScore.Text = state.HomeScore.ToString();
            lblAwayScore.Text = state.AwayScore.ToString();
            lblMid.Text = state.Sport == SportKind.Volleyball
                ? "ПАРТИИ  " + state.HomeSets.ToString() + " : " + state.AwaySets.ToString()
                : state.PeriodTitle();
            lblClock.Text = state.FormatClock();
            lblShot.Text = state.Sport == SportKind.Basketball && state.ShowShotClock ? "Атака " + state.FormatShotClock() : "";
            btnClock.Text = state.ClockRunning ? "Стоп" : "Старт";
            btnClock.BackColor = state.ClockRunning ? Danger : Good;
            bool basket = state.Sport == SportKind.Basketball;
            btnP2H.Visible = basket;
            btnP3H.Visible = basket;
            btnP2A.Visible = basket;
            btnP3A.Visible = basket;
            btnShot24.Visible = basket && state.ShowShotClock;
            btnShot14.Visible = basket && state.ShowShotClock;
            pnlVolley.Visible = state.Sport == SportKind.Volleyball;
            pnlBasket.Visible = basket;
            pnlFutsal.Visible = state.Sport == SportKind.Futsal;
            ShowTeamActions();
            lblServe.Text = state.HomeServe ? "Подача: " + state.HomeName : "Подача: " + state.AwayName;
            lblHomeTo.Text = "Тайм-ауты " + state.HomeTimeouts.ToString();
            lblAwayTo.Text = "Тайм-ауты " + state.AwayTimeouts.ToString();
            lblHomeToBk.Text = "Тайм-ауты " + state.HomeTimeouts.ToString();
            lblAwayToBk.Text = "Тайм-ауты " + state.AwayTimeouts.ToString();
            lblHomeToFs.Text = "Тайм-ауты " + state.HomeTimeouts.ToString();
            lblAwayToFs.Text = "Тайм-ауты " + state.AwayTimeouts.ToString();
            lblHomeFoulsBk.Text = state.HomeFouls.ToString();
            lblAwayFoulsBk.Text = state.AwayFouls.ToString();
            lblHomeFoulsFs.Text = state.HomeFouls.ToString();
            lblAwayFoulsFs.Text = state.AwayFouls.ToString();
            if (state.MatchOver)
                lblStatus.Text = "Матч окончен. Счёт не меняется, пока не начнёте новый матч.";
            else if (!string.IsNullOrEmpty(state.StatusText))
                lblStatus.Text = state.StatusText;
            uiBusy = false;
            LayoutPlay();
            MaybeOfferNextPeriod();
        }

        void TryAddPoint(bool home)
        {
            if (state.VolleyballSetReady())
            {
                OfferNextPeriod();
                return;
            }
            Send(home ? "POINT home 1" : "POINT away 1");
        }

        void MaybeOfferNextPeriod()
        {
            if (!state.VolleyballSetReady())
            {
                setOfferShown = false;
                return;
            }
            if (setOfferShown || setOfferOpen)
                return;
            setOfferShown = true;
            BeginInvoke(new Action(OfferNextPeriod));
        }

        void OfferNextPeriod()
        {
            if (setOfferOpen || !state.VolleyballSetReady())
                return;
            setOfferOpen = true;
            bool home = state.HomeScore > state.AwayScore;
            string leader = home ? state.HomeName : state.AwayName;
            string text = "Счёт " + state.HomeScore.ToString() + ":" + state.AwayScore.ToString()
                + ". Разница 2 очка.\r\nПерейти на следующий период? Партию получит " + leader + ".";
            DialogResult answer = MessageBox.Show(this, text, "Следующий период", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            setOfferOpen = false;
            if (answer == DialogResult.Yes)
                Send(home ? "SETS home 1" : "SETS away 1");
        }

        void LayoutPlay()
        {
            LayoutCards();
            LayoutScore();
            LayoutClock();
            LayoutVolley();
            LayoutBasket();
            LayoutFutsal();
        }

        void LayoutCards()
        {
            if (pnlPlay == null || pnlScore == null || pnlClock == null || pnlVolley == null)
                return;
            int w = pnlPlay.ClientSize.Width - 24;
            if (w < 1100)
                w = 1100;
            pnlScore.SetBounds(12, 12, w, 324);
            pnlClock.SetBounds(12, 348, w, 90);
            int top = 450;
            int h = pnlPlay.ClientSize.Height - top - 12;
            if (h < 180)
                h = 180;
            pnlVolley.SetBounds(12, top, w, h);
            pnlBasket.SetBounds(12, top, w, h);
            pnlFutsal.SetBounds(12, top, w, h);
        }

        void LayoutScore()
        {
            if (pnlScore == null || btnPointH == null || btnMinusH == null)
                return;
            int w = pnlScore.ClientSize.Width;
            int gap = 8;
            int plus = 210;
            int extra = 56;
            int minus = 56;
            int y = 150;
            int x = 16;
            btnPointH.SetBounds(x, y, plus, 44);
            x += plus + gap;
            if (btnP2H.Visible)
            {
                btnP2H.SetBounds(x, y, extra, 44);
                x += extra + gap;
            }
            if (btnP3H.Visible)
            {
                btnP3H.SetBounds(x, y, extra, 44);
                x += extra + gap;
            }
            btnMinusH.SetBounds(x, y, minus, 44);

            int right = w - 16;
            btnPointA.SetBounds(right - plus, y, plus, 44);
            right -= plus + gap;
            if (btnP2A.Visible)
            {
                right -= extra;
                btnP2A.SetBounds(right, y, extra, 44);
                right -= gap;
            }
            if (btnP3A.Visible)
            {
                right -= extra;
                btnP3A.SetBounds(right, y, extra, 44);
                right -= gap;
            }
            right -= minus;
            btnMinusA.SetBounds(right, y, minus, 44);

            lblHomeName.SetBounds(16, 40, 340, 28);
            lblHomeScore.SetBounds(16, 70, 220, 64);
            lblAwayName.SetBounds(w - 16 - 340, 40, 340, 28);
            lblAwayScore.SetBounds(w - 16 - 220, 70, 220, 64);
            int cx = (w - 280) / 2;
            lblMid.SetBounds(cx, 46, 280, 24);
            lblClock.SetBounds(cx, 72, 280, 46);
            lblShot.SetBounds(cx, 118, 280, 28);
            LayoutTeamActions(w);
        }

        void MoveTeamActionsToScore()
        {
            MoveToScore(lblTimeouts);
            MoveToScore(lblHomeTo);
            MoveToScore(lblAwayTo);
            MoveToScore(btnTimeH);
            MoveToScore(btnTimeA);
            MoveToScore(btnTimeHBack);
            MoveToScore(btnTimeABack);
            MoveToScore(btnSubH);
            MoveToScore(btnSubA);
            MoveToScore(btnSubMinusH);
            MoveToScore(btnSubMinusA);
            MoveToScore(lblHomeToBk);
            MoveToScore(lblAwayToBk);
            MoveToScore(btnTimeHBk);
            MoveToScore(btnTimeABk);
            MoveToScore(btnTimeHBkBack);
            MoveToScore(btnTimeABkBack);
            MoveToScore(lblHomeToFs);
            MoveToScore(lblAwayToFs);
            MoveToScore(btnTimeHFs);
            MoveToScore(btnTimeAFs);
            MoveToScore(btnTimeHFsBack);
            MoveToScore(btnTimeAFsBack);
            if (lblTimeouts != null)
                lblTimeouts.Visible = false;
        }

        void MoveToScore(Control control)
        {
            if (control == null || pnlScore == null)
                return;
            if (control.Parent != null)
                control.Parent.Controls.Remove(control);
            pnlScore.Controls.Add(control);
        }

        void ShowTeamActions()
        {
            bool volley = state.Sport == SportKind.Volleyball;
            bool basket = state.Sport == SportKind.Basketball;
            bool futsal = state.Sport == SportKind.Futsal;
            SetActionVisible(lblHomeTo, volley);
            SetActionVisible(lblAwayTo, volley);
            SetActionVisible(btnTimeH, volley);
            SetActionVisible(btnTimeA, volley);
            SetActionVisible(btnTimeHBack, volley);
            SetActionVisible(btnTimeABack, volley);
            SetActionVisible(btnSubH, volley);
            SetActionVisible(btnSubA, volley);
            SetActionVisible(btnSubMinusH, volley);
            SetActionVisible(btnSubMinusA, volley);
            SetActionVisible(lblHomeToBk, basket);
            SetActionVisible(lblAwayToBk, basket);
            SetActionVisible(btnTimeHBk, basket);
            SetActionVisible(btnTimeABk, basket);
            SetActionVisible(btnTimeHBkBack, basket);
            SetActionVisible(btnTimeABkBack, basket);
            SetActionVisible(lblHomeToFs, futsal);
            SetActionVisible(lblAwayToFs, futsal);
            SetActionVisible(btnTimeHFs, futsal);
            SetActionVisible(btnTimeAFs, futsal);
            SetActionVisible(btnTimeHFsBack, futsal);
            SetActionVisible(btnTimeAFsBack, futsal);
        }

        static void SetActionVisible(Control control, bool visible)
        {
            if (control != null)
                control.Visible = visible;
        }

        void LayoutTeamActions(int w)
        {
            int gap = 8;
            int col = 420;
            int maxCol = (w - 48) / 2;
            if (col > maxCol)
                col = maxCol;
            if (col < 300)
                col = 300;
            int homeX = 16;
            int awayX = w - 16 - col;
            int half = (col - gap) / 2;
            int rest = col - gap - half;
            int row1 = 226;
            int row2 = 272;
            Button timeH = btnTimeH;
            Button timeA = btnTimeA;
            Button backH = btnTimeHBack;
            Button backA = btnTimeABack;
            Label countH = lblHomeTo;
            Label countA = lblAwayTo;
            if (state.Sport == SportKind.Basketball)
            {
                timeH = btnTimeHBk;
                timeA = btnTimeABk;
                backH = btnTimeHBkBack;
                backA = btnTimeABkBack;
                countH = lblHomeToBk;
                countA = lblAwayToBk;
            }
            else if (state.Sport == SportKind.Futsal)
            {
                timeH = btnTimeHFs;
                timeA = btnTimeAFs;
                backH = btnTimeHFsBack;
                backA = btnTimeAFsBack;
                countH = lblHomeToFs;
                countA = lblAwayToFs;
            }
            if (countH != null)
                countH.Location = new Point(homeX, 198);
            if (countA != null)
                countA.Location = new Point(awayX + col - countA.PreferredSize.Width, 198);
            if (timeH != null)
                timeH.SetBounds(homeX, row1, half, 38);
            if (backH != null)
                backH.SetBounds(homeX + half + gap, row1, rest, 38);
            if (backA != null)
                backA.SetBounds(awayX, row1, rest, 38);
            if (timeA != null)
                timeA.SetBounds(awayX + rest + gap, row1, half, 38);
            int minusW = 56;
            int subW = col - gap - minusW;
            if (btnSubH != null)
                btnSubH.SetBounds(homeX, row2, subW, 36);
            if (btnSubMinusH != null)
                btnSubMinusH.SetBounds(homeX + subW + gap, row2, minusW, 36);
            if (btnSubMinusA != null)
                btnSubMinusA.SetBounds(awayX, row2, minusW, 36);
            if (btnSubA != null)
                btnSubA.SetBounds(awayX + minusW + gap, row2, subW, 36);
        }

        void LayoutClock()
        {
            if (pnlClock == null || btnNext == null || btnUndo == null)
                return;
            int w = pnlClock.ClientSize.Width;
            int y = Math.Max(16, (pnlClock.ClientSize.Height - 44) / 2);
            btnClock.Top = y;
            btnClock.Height = 44;
            Control reset = null;
            foreach (Control child in pnlClock.Controls)
            {
                Button b = child as Button;
                if (b != null && b.Text == "Сброс")
                    reset = b;
            }
            if (reset != null)
            {
                reset.Top = y;
                reset.Height = 44;
            }
            numClockMin.Top = y + 12;
            numClockSec.Top = y + 12;
            foreach (Control child in pnlClock.Controls)
            {
                Label caption = child as Label;
                if (caption != null && (caption.Text == "Мин" || caption.Text == "Сек"))
                    caption.Top = y - 2;
            }
            foreach (Control child in pnlClock.Controls)
            {
                Button b = child as Button;
                if (b != null && b.Text == "Задать время")
                    b.Top = y + 4;
            }
            btnShot24.Top = y + 4;
            btnShot14.Top = y + 4;
            btnUndo.SetBounds(w - 16 - 90, y, 90, 44);
            btnNext.SetBounds(btnUndo.Left - 8 - 180, y, 180, 44);
        }

        void LayoutVolley()
        {
            if (pnlVolley == null || btnServeH == null || btnNewVb == null)
                return;
            int gap = 8;
            int col = 230;
            int rowW = col + gap + col;
            int x = (pnlVolley.ClientSize.Width - rowW) / 2;
            if (x < 16)
                x = 16;
            btnServeH.SetBounds(x, 68, col, 40);
            btnServeA.SetBounds(x + col + gap, 68, col, 40);
            btnSetH.SetBounds(x, 120, col, 38);
            btnSetA.SetBounds(x + col + gap, 120, col, 38);
            int bottomW = 160 + gap + 120 + gap + 160;
            int bx = (pnlVolley.ClientSize.Width - bottomW) / 2;
            if (bx < 16)
                bx = 16;
            btnSwapVb.SetBounds(bx, 170, 160, 38);
            btnHornVb.SetBounds(btnSwapVb.Right + gap, 170, 120, 38);
            btnNewVb.SetBounds(btnHornVb.Right + gap, 170, 160, 38);
            foreach (Control child in pnlVolley.Controls)
            {
                Label caption = child as Label;
                if (caption != null && caption.Text == "Волейбол")
                    caption.Left = (pnlVolley.ClientSize.Width - caption.Width) / 2;
            }
            if (lblServe != null)
                lblServe.Left = (pnlVolley.ClientSize.Width - lblServe.Width) / 2;
        }

        void LayoutBasket()
        {
        }

        void LayoutFutsal()
        {
        }

        void OnHotkey(object sender, KeyEventArgs e)
        {
            if (!client.Connected || ActiveControl is TextBox)
                return;
            if (e.Control && e.KeyCode == Keys.Z)
            {
                Send("UNDO");
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space)
            {
                Send("CLOCK toggle");
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1)
            {
                if (e.Shift) Send("POINT home -1");
                else TryAddPoint(true);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2)
            {
                if (e.Shift) Send("POINT away -1");
                else TryAddPoint(false);
                e.Handled = true;
            }
        }

        string JudgeFile()
        {
            return Path.Combine(AppSettings.DirPath(), "judge.txt");
        }

        void LoadLastAddress()
        {
            try
            {
                string path = JudgeFile();
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path);
                if (lines.Length > 0 && lines[0].Trim().Length > 0) txtIp.Text = lines[0].Trim();
                if (lines.Length > 1 && lines[1].Trim().Length > 0) txtPort.Text = lines[1].Trim();
            }
            catch { }
        }

        void SaveLastAddress()
        {
            try
            {
                File.WriteAllText(JudgeFile(), txtIp.Text.Trim() + "\r\n" + txtPort.Text.Trim() + "\r\n");
            }
            catch { }
        }

        Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.Font = new Font("Segoe UI", size, style);
            return l;
        }

        Label MakeCaption(string text, int x, int y)
        {
            Label l = MakeLabel(text, 9f, FontStyle.Regular, TextDim);
            l.Location = new Point(x, y);
            l.AutoSize = true;
            return l;
        }

        TextBox MakeText(int x, int y, int w, string text)
        {
            TextBox t = new TextBox();
            t.Location = new Point(x, y);
            t.Size = new Size(w, 26);
            t.Text = text;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = CardAlt;
            t.ForeColor = TextMain;
            return t;
        }

        Button MakeButton(string text, int x, int y, int w, int h, Color back)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.Tag = back;
            b.ForeColor = TextMain;
            b.Cursor = Cursors.Hand;
            return b;
        }

        Panel MakeCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = Card;
            return p;
        }

        NumericUpDown MakeNum(int x, int y, int w, int min, int max, int val)
        {
            NumericUpDown n = new NumericUpDown();
            n.Location = new Point(x, y);
            n.Size = new Size(w, 26);
            n.Minimum = min;
            n.Maximum = max;
            n.Value = val;
            n.BackColor = CardAlt;
            n.ForeColor = TextMain;
            return n;
        }
    }
}
