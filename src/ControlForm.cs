using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class ControlForm : Form
    {
        readonly MatchState state;
        readonly AppSettings settings;
        readonly List<MatchState> undo;
        readonly ScoreboardForm boardForm;
        readonly ScoreboardForm rosterForm;
        readonly ScoreboardControl preview;
        readonly RosterBoardControl rosterPreview;
        readonly ScoreServer server;
        readonly VmixScoreServer vmix;
        readonly Timer tick;
        readonly object stateGate = new object();
        DateTime lastTick;
        DateTime lastBroadcast;
        DateTime lastSave;
        DateTime lastBoardPaint;
        bool uiBusy;
        bool soundArmedClock;
        bool soundArmedShot;
        bool boardAnimWas;
        Panel settingsBody;
        Panel settingsCanvas;
        SettingsScrollFilter settingsWheel;

        ComboBox cmbMonitor;
        ComboBox cmbMonitor2;
        CheckBox chkFullscreen;
        CheckBox chkFullscreen2;
        CheckBox chkBoardTop;
        CheckBox chkControlTop;
        CheckBox chkSound;
        CheckBox chkShot;
        TextBox txtTournament;
        TextBox txtHome;
        TextBox txtAway;
        TextBox txtHomeShort;
        TextBox txtAwayShort;
        TextBox txtPort;
        Panel pnlHomeColor;
        Panel pnlAwayColor;
        Label lblStatus;
        Label lblBoardState;
        Label lblRosterState;
        Label lblLive;
        Label lblNet;
        Label lblVmix;
        Label lblUpdate;
        Label lblIps;
        Label lblBackground;
        Button btnUpdateApply;
        UpdateInfo availableUpdate;
        bool updateBusy;
        Button btnLogoH;
        Button btnLogoA;
        Button btnSportVb;
        Button btnSportBk;
        Button btnSportFs;
        Button btnShow;
        Button btnHide;
        Panel pnlVolley;
        Panel pnlBasket;
        Panel pnlFutsal;
        NumericUpDown numVbSet;
        NumericUpDown numVbTie;
        NumericUpDown numBkPeriod;
        NumericUpDown numBkOt;
        NumericUpDown numFsHalf;
        NumericUpDown numFsOt;

        static readonly Color Bg = Color.FromArgb(16, 19, 26);
        static readonly Color Card = Color.FromArgb(28, 34, 46);
        static readonly Color CardAlt = Color.FromArgb(36, 43, 58);
        static readonly Color TextMain = Color.FromArgb(236, 239, 245);
        static readonly Color TextDim = Color.FromArgb(156, 166, 184);
        static readonly Color Accent = Color.FromArgb(232, 184, 74);
        static readonly Color Good = Color.FromArgb(46, 160, 98);
        static readonly Color Danger = Color.FromArgb(196, 64, 64);

        public ControlForm()
        {
            state = new MatchState();
            settings = new AppSettings();
            undo = new List<MatchState>();
            bool restored = settings.Load(state);
            if (restored)
                state.ApplySportDefaults(state.Sport, false);

            boardForm = new ScoreboardForm(state);
            rosterForm = new ScoreboardForm(new RosterBoardControl(state));
            preview = new ScoreboardControl(state);
            preview.ScoreAnimationEnabled = false;
            rosterPreview = new RosterBoardControl(state);
            server = new ScoreServer();
            vmix = new VmixScoreServer(BuildScoreJson);
            tick = new Timer();
            tick.Interval = 50;
            tick.Tick += OnTick;
            lastTick = DateTime.UtcNow;
            lastBroadcast = DateTime.MinValue;
            lastSave = DateTime.UtcNow;
            lastBoardPaint = DateTime.MinValue;
            state.Changed += OnStateChanged;
            server.CommandReceived += OnRemoteCommand;
            server.ClientsChanged += OnClientsChanged;

            BuildUi();
            ApplyLoadedSettings();
            RefreshMonitorList();
            RefreshUi();
            StartServer();
            StartVmixServer();
            tick.Start();

            if (restored)
                state.StatusText = "Восстановлен последний матч";
            lblStatus.Text = state.StatusText;
        }

        void BuildUi()
        {
            Text = "Спортивное табло — настройки";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1260, 640);
            Size = new Size(1400, 1000);
            BackColor = Bg;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            DoubleBuffered = true;

            Panel top = MakePanel(DockStyle.Top, 78, Bg);
            Label title = MakeLabel("НАСТРОЙКИ ТАБЛО", 22f, FontStyle.Bold, Accent);
            title.Location = new Point(18, 10);
            title.AutoSize = true;
            top.Controls.Add(title);
            Label sub = MakeLabel("Команды, правила, монитор и адрес для судейского пульта", 10f, FontStyle.Regular, TextDim);
            sub.Location = new Point(20, 46);
            sub.AutoSize = true;
            top.Controls.Add(sub);

            btnSportVb = MakeSportButton("Волейбол", 520, 18);
            btnSportBk = MakeSportButton("Баскетбол", 670, 18);
            btnSportFs = MakeSportButton("Футзал", 820, 18);
            btnSportVb.Click += delegate { ChangeSport(SportKind.Volleyball); };
            btnSportBk.Click += delegate { ChangeSport(SportKind.Basketball); };
            btnSportFs.Click += delegate { ChangeSport(SportKind.Futsal); };
            top.Controls.Add(btnSportVb);
            top.Controls.Add(btnSportBk);
            top.Controls.Add(btnSportFs);

            txtTournament = MakeText(980, 24, 300, state.Tournament);
            txtTournament.TextChanged += delegate
            {
                if (uiBusy) return;
                state.Tournament = txtTournament.Text;
                state.Notify();
            };
            top.Controls.Add(MakeCaption("Турнир", 980, 6));
            top.Controls.Add(txtTournament);

            Panel bottom = MakePanel(DockStyle.Bottom, 46, Color.FromArgb(12, 14, 20));
            lblStatus = MakeLabel("Готово", 10f, FontStyle.Regular, TextDim);
            lblStatus.Location = new Point(16, 12);
            lblStatus.AutoSize = true;
            bottom.Controls.Add(lblStatus);

            Panel left = MakePanel(DockStyle.Left, 520, Bg);
            left.Padding = new Padding(12);
            BuildLeft(left);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Bg;
            right.Padding = new Padding(8, 8, 12, 8);
            BuildRight(right);

            settingsCanvas = new Panel();
            settingsCanvas.BackColor = Bg;
            settingsCanvas.Location = new Point(0, 0);
            settingsCanvas.Controls.Add(right);
            settingsCanvas.Controls.Add(left);

            settingsBody = new Panel();
            settingsBody.Dock = DockStyle.Fill;
            settingsBody.AutoScroll = true;
            settingsBody.BackColor = Bg;
            settingsBody.Controls.Add(settingsCanvas);
            settingsBody.Resize += delegate { LayoutSettingsCanvas(); };

            Controls.Add(settingsBody);
            Controls.Add(bottom);
            Controls.Add(top);

            settingsWheel = new SettingsScrollFilter(this);
            Application.AddMessageFilter(settingsWheel);
            Shown += delegate
            {
                FitSettingsToScreen();
                LayoutSettingsCanvas();
            };
            FormClosing += OnClosing;
        }

        void FitSettingsToScreen()
        {
            Rectangle work = Screen.FromControl(this).WorkingArea;
            int maxW = Math.Max(MinimumSize.Width, work.Width - 24);
            int maxH = Math.Max(MinimumSize.Height, work.Height - 24);
            int w = Width;
            int h = Height;
            if (w > maxW) w = maxW;
            if (h > maxH) h = maxH;
            if (w != Width || h != Height)
                Size = new Size(w, h);
            if (Left < work.Left) Left = work.Left;
            if (Top < work.Top) Top = work.Top;
            if (Right > work.Right) Left = Math.Max(work.Left, work.Right - Width);
            if (Bottom > work.Bottom) Top = Math.Max(work.Top, work.Bottom - Height);
        }

        void LayoutSettingsCanvas()
        {
            if (settingsBody == null || settingsCanvas == null)
                return;
            int contentHeight = 1220;
            int width = settingsBody.ClientSize.Width;
            int height = settingsBody.ClientSize.Height;
            if (width < 1) width = 1;
            if (height < 1) height = 1;
            if (height < contentHeight)
                height = contentHeight;
            settingsCanvas.Size = new Size(width, height);
        }

        internal bool HandleSettingsWheel(ref Message m)
        {
            if (m.Msg != 0x020A || settingsBody == null || !settingsBody.VerticalScroll.Visible)
                return false;
            if (!Visible || WindowState == FormWindowState.Minimized)
                return false;
            if (!RectangleToScreen(ClientRectangle).Contains(Cursor.Position))
                return false;
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xffff);
            int y = -settingsBody.AutoScrollPosition.Y - delta;
            if (y < 0) y = 0;
            settingsBody.AutoScrollPosition = new Point(-settingsBody.AutoScrollPosition.X, y);
            return true;
        }

        sealed class SettingsScrollFilter : IMessageFilter
        {
            readonly ControlForm owner;

            public SettingsScrollFilter(ControlForm owner)
            {
                this.owner = owner;
            }

            public bool PreFilterMessage(ref Message m)
            {
                return owner.HandleSettingsWheel(ref m);
            }
        }

        void BuildLeft(Panel left)
        {
            Panel teams = MakeCard(12, 8, 496, 196);
            teams.Controls.Add(MakeCaption("Команды", 12, 8));
            teams.Controls.Add(MakeCaption("Хозяева", 12, 36));
            txtHome = MakeText(12, 56, 250, state.HomeName);
            txtHomeShort = MakeText(270, 56, 70, state.HomeShort);
            pnlHomeColor = MakeColorPanel(348, 56, state.HomeColor);
            txtHome.TextChanged += delegate { if (!uiBusy) { state.HomeName = txtHome.Text; state.Notify(); } };
            txtHomeShort.TextChanged += delegate { if (!uiBusy) { state.HomeShort = txtHomeShort.Text; state.Notify(); } };
            pnlHomeColor.Click += delegate { PickColor(true); };
            teams.Controls.Add(txtHome);
            teams.Controls.Add(txtHomeShort);
            teams.Controls.Add(pnlHomeColor);

            teams.Controls.Add(MakeCaption("Гости", 12, 92));
            txtAway = MakeText(12, 112, 250, state.AwayName);
            txtAwayShort = MakeText(270, 112, 70, state.AwayShort);
            pnlAwayColor = MakeColorPanel(348, 112, state.AwayColor);
            txtAway.TextChanged += delegate { if (!uiBusy) { state.AwayName = txtAway.Text; state.Notify(); } };
            txtAwayShort.TextChanged += delegate { if (!uiBusy) { state.AwayShort = txtAwayShort.Text; state.Notify(); } };
            pnlAwayColor.Click += delegate { PickColor(false); };
            teams.Controls.Add(txtAway);
            teams.Controls.Add(txtAwayShort);
            teams.Controls.Add(pnlAwayColor);

            btnLogoH = MakeButton("Логотип", 12, 150, 200, 32, CardAlt);
            btnLogoA = MakeButton("Логотип", 218, 150, 200, 32, CardAlt);
            btnLogoH.AutoEllipsis = true;
            btnLogoA.AutoEllipsis = true;
            Button btnClearLogo = MakeButton("Сброс", 424, 150, 64, 32, CardAlt);
            btnLogoH.Click += delegate { PickLogo(true); };
            btnLogoA.Click += delegate { PickLogo(false); };
            btnClearLogo.Click += delegate
            {
                state.HomeLogoPath = "";
                state.AwayLogoPath = "";
                state.Notify();
            };
            teams.Controls.Add(btnLogoH);
            teams.Controls.Add(btnLogoA);
            teams.Controls.Add(btnClearLogo);
            left.Controls.Add(teams);

            Panel live = MakeCard(12, 216, 496, 150);
            live.Controls.Add(MakeCaption("Текущий матч, только просмотр", 12, 8));
            lblLive = MakeLabel("0 : 0", 28f, FontStyle.Bold, TextMain);
            lblLive.Location = new Point(12, 32);
            lblLive.Size = new Size(470, 50);
            live.Controls.Add(lblLive);
            Label hint = MakeLabel("Счёт, таймер и фолы ведёт судейский пульт по сети.", 9.5f, FontStyle.Regular, TextDim);
            hint.Location = new Point(12, 90);
            hint.Size = new Size(470, 42);
            live.Controls.Add(hint);
            left.Controls.Add(live);

            Panel actions = MakeCard(12, 378, 496, 120);
            Button btnNew = MakeButton("Новый матч", 12, 16, 230, 40, Accent);
            btnNew.ForeColor = Color.FromArgb(20, 20, 20);
            Button btnSwap = MakeButton("Сменить стороны", 252, 16, 230, 40, CardAlt);
            Button btnHorn = MakeButton("Сирена", 12, 66, 470, 36, CardAlt);
            btnNew.Click += delegate { NewMatch(); };
            btnSwap.Click += delegate
            {
                lock (stateGate)
                {
                    PushUndo();
                    state.SwapSides();
                }
                SyncTeamFields();
            };
            btnHorn.Click += delegate { Horn(); };
            actions.Controls.Add(btnNew);
            actions.Controls.Add(btnSwap);
            actions.Controls.Add(btnHorn);
            left.Controls.Add(actions);

            Panel rules = MakeCard(12, 510, 496, 170);
            pnlVolley = new Panel();
            pnlVolley.Dock = DockStyle.Fill;
            pnlVolley.BackColor = Card;
            BuildVolley(pnlVolley);
            pnlBasket = new Panel();
            pnlBasket.Dock = DockStyle.Fill;
            pnlBasket.BackColor = Card;
            BuildBasket(pnlBasket);
            pnlFutsal = new Panel();
            pnlFutsal.Dock = DockStyle.Fill;
            pnlFutsal.BackColor = Card;
            BuildFutsal(pnlFutsal);
            rules.Controls.Add(pnlFutsal);
            rules.Controls.Add(pnlBasket);
            rules.Controls.Add(pnlVolley);
            left.Controls.Add(rules);

            Panel updates = MakeCard(12, 692, 496, 148);
            updates.Controls.Add(MakeCaption("Обновления", 12, 8));
            lblUpdate = MakeLabel("Версия " + AppVersion.Current + ". Нажмите «Проверить обновления».", 10f, FontStyle.Regular, TextDim);
            lblUpdate.Location = new Point(12, 36);
            lblUpdate.Size = new Size(472, 42);
            updates.Controls.Add(lblUpdate);
            Button btnUpdateCheck = MakeButton("Проверить обновления", 12, 90, 230, 36, CardAlt);
            btnUpdateCheck.Click += delegate { CheckForUpdates(); };
            updates.Controls.Add(btnUpdateCheck);
            btnUpdateApply = MakeButton("Обновить", 252, 90, 230, 36, Good);
            btnUpdateApply.Enabled = false;
            btnUpdateApply.Click += delegate { ApplyUpdate(); };
            updates.Controls.Add(btnUpdateApply);
            left.Controls.Add(updates);
        }

        void BuildRight(Panel right)
        {
            Panel previewCard = MakeCard(0, 0, 820, 268);
            previewCard.Dock = DockStyle.Top;
            previewCard.Height = 268;
            previewCard.Padding = new Padding(8);
            Panel previewLeft = new Panel();
            previewLeft.BackColor = Card;
            Panel previewRight = new Panel();
            previewRight.BackColor = Card;
            Label capScore = MakeCaption("Предпросмотр табло 1 — счёт", 0, 0);
            Label capRoster = MakeCaption("Предпросмотр табло 2 — составы", 0, 0);
            preview.Dock = DockStyle.Fill;
            rosterPreview.Dock = DockStyle.Fill;
            previewLeft.Controls.Add(preview);
            previewRight.Controls.Add(rosterPreview);
            previewCard.Controls.Add(previewLeft);
            previewCard.Controls.Add(previewRight);
            previewCard.Controls.Add(capScore);
            previewCard.Controls.Add(capRoster);
            previewCard.Resize += delegate
            {
                int gap = 8;
                int top = 22;
                int half = Math.Max(80, (previewCard.ClientSize.Width - 16 - gap) / 2);
                int h = Math.Max(60, previewCard.ClientSize.Height - top - 8);
                capScore.Location = new Point(8, 4);
                capRoster.Location = new Point(8 + half + gap, 4);
                previewLeft.SetBounds(8, top, half, h);
                previewRight.SetBounds(8 + half + gap, top, half, h);
            };

            Panel output = MakeCard(0, 0, 820, 248);
            output.Dock = DockStyle.Top;
            output.Height = 248;
            output.Controls.Add(MakeCaption("Табло 1 — счёт", 12, 8));
            cmbMonitor = MakeMonitorCombo(12, 32, 360);
            cmbMonitor.SelectedIndexChanged += delegate
            {
                if (uiBusy) return;
                MonitorItem item = cmbMonitor.SelectedItem as MonitorItem;
                if (item != null)
                    settings.MonitorDevice = item.DeviceName;
                if (boardForm.Visible)
                    ShowBoard();
            };
            Button btnRefreshMon = MakeButton("Обновить", 380, 30, 100, 30, CardAlt);
            btnRefreshMon.Click += delegate { RefreshMonitorList(); };
            output.Controls.Add(cmbMonitor);
            output.Controls.Add(btnRefreshMon);

            chkFullscreen = MakeCheck("На весь экран", 12, 70);
            chkBoardTop = MakeCheck("Табло поверх окон", 150, 70);
            chkControlTop = MakeCheck("Окно поверх окон", 310, 70);
            chkSound = MakeCheck("Звук", 470, 70);
            chkFullscreen.CheckedChanged += delegate { settings.Fullscreen = chkFullscreen.Checked; if (boardForm.Visible) ShowBoard(); };
            chkBoardTop.CheckedChanged += delegate
            {
                settings.BoardTopMost = chkBoardTop.Checked;
                boardForm.TopMost = settings.BoardTopMost;
                rosterForm.TopMost = settings.BoardTopMost;
            };
            chkControlTop.CheckedChanged += delegate { settings.ControlTopMost = chkControlTop.Checked; TopMost = settings.ControlTopMost; };
            chkSound.CheckedChanged += delegate { settings.SoundEnabled = chkSound.Checked; };
            output.Controls.Add(chkFullscreen);
            output.Controls.Add(chkBoardTop);
            output.Controls.Add(chkControlTop);
            output.Controls.Add(chkSound);

            btnShow = MakeButton("Показать табло", 500, 28, 150, 34, Good);
            btnHide = MakeButton("Скрыть табло", 658, 28, 140, 34, Danger);
            btnShow.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHide.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnShow.Click += delegate { ShowBoard(); };
            btnHide.Click += delegate { HideBoard(); };
            output.Controls.Add(btnShow);
            output.Controls.Add(btnHide);
            lblBoardState = MakeLabel("Табло скрыто", 9f, FontStyle.Regular, TextDim);
            lblBoardState.Location = new Point(12, 96);
            lblBoardState.AutoSize = true;
            output.Controls.Add(lblBoardState);

            output.Controls.Add(MakeCaption("Табло 2 — составы", 12, 122));
            cmbMonitor2 = MakeMonitorCombo(12, 146, 360);
            cmbMonitor2.SelectedIndexChanged += delegate
            {
                if (uiBusy) return;
                MonitorItem item = cmbMonitor2.SelectedItem as MonitorItem;
                if (item != null)
                    settings.MonitorDevice2 = item.DeviceName;
                if (rosterForm.Visible)
                    ShowRoster();
            };
            output.Controls.Add(cmbMonitor2);
            chkFullscreen2 = MakeCheck("На весь экран", 12, 184);
            chkFullscreen2.CheckedChanged += delegate { settings.Fullscreen2 = chkFullscreen2.Checked; if (rosterForm.Visible) ShowRoster(); };
            output.Controls.Add(chkFullscreen2);
            Button btnPlayers = MakeButton("Список игроков", 160, 180, 150, 32, CardAlt);
            btnPlayers.Click += delegate { EditPlayers(); };
            output.Controls.Add(btnPlayers);
            Button btnShow2 = MakeButton("Показать составы", 500, 142, 150, 34, Good);
            Button btnHide2 = MakeButton("Скрыть составы", 658, 142, 140, 34, Danger);
            btnShow2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHide2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnShow2.Click += delegate { ShowRoster(); };
            btnHide2.Click += delegate { HideRoster(); };
            output.Controls.Add(btnShow2);
            output.Controls.Add(btnHide2);
            lblRosterState = MakeLabel("Составы скрыты", 9f, FontStyle.Regular, TextDim);
            lblRosterState.Location = new Point(12, 216);
            lblRosterState.AutoSize = true;
            output.Controls.Add(lblRosterState);
            output.Resize += delegate
            {
                btnHide.Left = Math.Max(12, output.ClientSize.Width - btnHide.Width - 12);
                btnShow.Left = Math.Max(12, btnHide.Left - btnShow.Width - 8);
                btnHide2.Left = btnHide.Left;
                btnShow2.Left = btnShow.Left;
            };

            Panel bg = MakeCard(0, 0, 820, 118);
            bg.Dock = DockStyle.Top;
            bg.Height = 118;
            bg.Controls.Add(MakeCaption("Фон табло", 12, 8));
            Button btnBg = MakeButton("Изменить фон", 12, 32, 150, 32, CardAlt);
            Button btnBgReset = MakeButton("Фон по умолчанию", 170, 32, 170, 32, CardAlt);
            btnBg.Click += delegate { PickBackground(); };
            btnBgReset.Click += delegate
            {
                state.BackgroundPath = "";
                state.Notify();
                RefreshBackgroundLabel();
            };
            bg.Controls.Add(btnBg);
            bg.Controls.Add(btnBgReset);
            lblBackground = MakeLabel("", 9.5f, FontStyle.Regular, TextDim);
            lblBackground.Location = new Point(356, 38);
            lblBackground.Size = new Size(440, 24);
            bg.Controls.Add(lblBackground);
            Button btnTourLogo = MakeButton("Логотип турнира", 12, 74, 170, 32, CardAlt);
            Button btnTourLogoClear = MakeButton("Убрать логотип", 190, 74, 150, 32, CardAlt);
            btnTourLogo.Click += delegate { PickTournamentLogo(); };
            btnTourLogoClear.Click += delegate
            {
                state.TournamentLogoPath = "";
                state.Notify();
            };
            bg.Controls.Add(btnTourLogo);
            bg.Controls.Add(btnTourLogoClear);

            Panel net = MakeCard(0, 0, 820, 220);
            net.Dock = DockStyle.Fill;
            net.Controls.Add(MakeCaption("Судейский пульт подключается по IP", 12, 10));
            lblIps = MakeLabel("", 12f, FontStyle.Bold, Accent);
            lblIps.Location = new Point(12, 36);
            lblIps.Size = new Size(780, 90);
            net.Controls.Add(lblIps);
            net.Controls.Add(MakeCaption("Порт", 12, 136));
            txtPort = MakeText(12, 156, 90, settings.Port.ToString());
            net.Controls.Add(txtPort);
            Button btnRestart = MakeButton("Применить порт", 112, 154, 140, 30, CardAlt);
            btnRestart.Click += delegate { ApplyPort(); };
            net.Controls.Add(btnRestart);
            lblNet = MakeLabel("Сервер запускается...", 10f, FontStyle.Regular, TextDim);
            lblNet.Location = new Point(270, 160);
            lblNet.AutoSize = true;
            net.Controls.Add(lblNet);
            Label fw = MakeLabel("На компьютере судьи запустите Sudya.exe и укажите IP этого компьютера. Разрешите порт в брандмауэре Windows.", 9.5f, FontStyle.Regular, TextDim);
            fw.Location = new Point(12, 194);
            fw.Size = new Size(800, 40);
            net.Controls.Add(fw);
            net.Controls.Add(MakeCaption("vMix — счёт в прямом эфире", 12, 236));
            lblVmix = MakeLabel("", 10f, FontStyle.Bold, Accent);
            lblVmix.Location = new Point(12, 256);
            lblVmix.Size = new Size(520, 96);
            net.Controls.Add(lblVmix);
            Button btnVmix = MakeButton("Добавить нижний счёт", 548, 254, 220, 30, Good);
            btnVmix.Click += delegate { AddBrowserToVmix(vmix.LocalUrl, "Нижний счёт добавлен в vMix"); };
            net.Controls.Add(btnVmix);
            Button btnVmixCorner = MakeButton("Добавить плашку слева", 548, 288, 220, 30, Good);
            btnVmixCorner.Click += delegate { AddBrowserToVmix(vmix.CornerUrl, "Плашка слева добавлена в vMix"); };
            net.Controls.Add(btnVmixCorner);
            Label vmixHint = MakeLabel("Плашки раздельные. Нижний счёт и левая плашка добавляются в vMix отдельными браузерными входами.", 9.5f, FontStyle.Regular, TextDim);
            vmixHint.Location = new Point(12, 356);
            vmixHint.Size = new Size(780, 28);
            net.Controls.Add(vmixHint);

            right.Controls.Add(net);
            right.Controls.Add(bg);
            right.Controls.Add(output);
            right.Controls.Add(previewCard);
        }

        void BuildVolley(Panel p)
        {
            p.Controls.Add(MakeCaption("Правила волейбола", 12, 8));
            p.Controls.Add(MakeCaption("Очки в сете", 12, 40));
            numVbSet = MakeNum(12, 62, 70, 1, 99, 25);
            p.Controls.Add(MakeCaption("Тай-брейк", 100, 40));
            numVbTie = MakeNum(100, 62, 70, 1, 99, 15);
            numVbSet.ValueChanged += delegate
            {
                if (uiBusy) return;
                state.VolleyballSetPoints = (int)numVbSet.Value;
                state.Notify();
            };
            numVbTie.ValueChanged += delegate
            {
                if (uiBusy) return;
                state.VolleyballTiePoints = (int)numVbTie.Value;
                state.Notify();
            };
            p.Controls.Add(numVbSet);
            p.Controls.Add(numVbTie);
            Label hint = MakeLabel("Партия закрывается кнопкой на судейском пульте.", 9.5f, FontStyle.Regular, TextDim);
            hint.Location = new Point(12, 104);
            hint.AutoSize = true;
            p.Controls.Add(hint);
        }

        void BuildBasket(Panel p)
        {
            p.Controls.Add(MakeCaption("Правила баскетбола", 12, 8));
            p.Controls.Add(MakeCaption("Четверть, мин", 12, 40));
            numBkPeriod = MakeNum(12, 62, 70, 1, 20, 10);
            p.Controls.Add(MakeCaption("Овертайм, мин", 100, 40));
            numBkOt = MakeNum(100, 62, 70, 1, 20, 5);
            numBkPeriod.ValueChanged += delegate
            {
                if (uiBusy) return;
                state.BasketballPeriodMinutes = (int)numBkPeriod.Value;
                if (state.Sport == SportKind.Basketball && !state.ClockRunning && state.Period <= 4)
                    state.ResetClock();
                state.Notify();
            };
            numBkOt.ValueChanged += delegate
            {
                if (uiBusy) return;
                state.BasketballOtMinutes = (int)numBkOt.Value;
                state.Notify();
            };
            p.Controls.Add(numBkPeriod);
            p.Controls.Add(numBkOt);
            chkShot = MakeCheck("Показывать 24 секунды", 12, 108);
            chkShot.CheckedChanged += delegate
            {
                if (uiBusy) return;
                state.ShowShotClock = chkShot.Checked;
                state.Notify();
            };
            p.Controls.Add(chkShot);
        }

        void BuildFutsal(Panel p)
        {
            p.Controls.Add(MakeCaption("Правила футзала", 12, 8));
            p.Controls.Add(MakeCaption("Тайм, мин", 12, 40));
            numFsHalf = MakeNum(12, 62, 70, 1, 45, 20);
            p.Controls.Add(MakeCaption("Доп. время, мин", 100, 40));
            numFsOt = MakeNum(100, 62, 70, 1, 20, 5);
            numFsHalf.ValueChanged += delegate
            {
                if (uiBusy) return;
                state.FutsalHalfMinutes = (int)numFsHalf.Value;
                if (state.Sport == SportKind.Futsal && !state.ClockRunning && state.Period <= 2)
                    state.ResetClock();
                state.Notify();
            };
            numFsOt.ValueChanged += delegate
            {
                if (uiBusy) return;
                state.FutsalOtMinutes = (int)numFsOt.Value;
                state.Notify();
            };
            p.Controls.Add(numFsHalf);
            p.Controls.Add(numFsOt);
            Label hint = MakeLabel("После 5 командных фолов следующий фол — штрафной.", 9.5f, FontStyle.Regular, TextDim);
            hint.Location = new Point(12, 108);
            hint.AutoSize = true;
            p.Controls.Add(hint);
        }

        void ApplyLoadedSettings()
        {
            uiBusy = true;
            chkFullscreen.Checked = settings.Fullscreen;
            chkFullscreen2.Checked = settings.Fullscreen2;
            chkBoardTop.Checked = settings.BoardTopMost;
            chkControlTop.Checked = settings.ControlTopMost;
            chkSound.Checked = settings.SoundEnabled;
            TopMost = settings.ControlTopMost;
            txtTournament.Text = state.Tournament;
            txtHome.Text = state.HomeName;
            txtAway.Text = state.AwayName;
            txtHomeShort.Text = state.HomeShort;
            txtAwayShort.Text = state.AwayShort;
            pnlHomeColor.BackColor = state.HomeColor;
            pnlAwayColor.BackColor = state.AwayColor;
            numVbSet.Value = Clamp(state.VolleyballSetPoints, 1, 99);
            numVbTie.Value = Clamp(state.VolleyballTiePoints, 1, 99);
            numBkPeriod.Value = Clamp(state.BasketballPeriodMinutes, 1, 20);
            numBkOt.Value = Clamp(state.BasketballOtMinutes, 1, 20);
            numFsHalf.Value = Clamp(state.FutsalHalfMinutes, 1, 45);
            numFsOt.Value = Clamp(state.FutsalOtMinutes, 1, 20);
            chkShot.Checked = state.ShowShotClock;
            txtPort.Text = settings.Port.ToString();
            uiBusy = false;
        }

        ComboBox MakeMonitorCombo(int x, int y, int w)
        {
            ComboBox cmb = new ComboBox();
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb.Location = new Point(x, y);
            cmb.Size = new Size(w, 28);
            cmb.FlatStyle = FlatStyle.Flat;
            cmb.BackColor = CardAlt;
            cmb.ForeColor = TextMain;
            return cmb;
        }

        void RefreshMonitorList()
        {
            uiBusy = true;
            FillMonitorCombo(cmbMonitor, settings.MonitorDevice, true);
            MonitorItem chosen = cmbMonitor.SelectedItem as MonitorItem;
            if (chosen != null)
                settings.MonitorDevice = chosen.DeviceName;
            string second = settings.MonitorDevice2;
            if (string.IsNullOrEmpty(second))
                second = OtherMonitor(settings.MonitorDevice);
            FillMonitorCombo(cmbMonitor2, second, false);
            MonitorItem chosen2 = cmbMonitor2.SelectedItem as MonitorItem;
            if (chosen2 != null)
                settings.MonitorDevice2 = chosen2.DeviceName;
            uiBusy = false;
        }

        void FillMonitorCombo(ComboBox cmb, string keep, bool preferSecondary)
        {
            cmb.Items.Clear();
            Screen[] screens = Screen.AllScreens;
            int pick = 0;
            int firstSecondary = -1;
            for (int i = 0; i < screens.Length; i++)
            {
                Screen sc = screens[i];
                MonitorItem item = new MonitorItem();
                item.DeviceName = sc.DeviceName;
                item.Screen = sc;
                string role = sc.Primary ? "основной" : "дополнительный";
                item.Title = string.Format("Монитор {0}: {1}×{2} ({3})", i + 1, sc.Bounds.Width, sc.Bounds.Height, role);
                cmb.Items.Add(item);
                if (!string.IsNullOrEmpty(keep) && sc.DeviceName == keep)
                    pick = i;
                if (!sc.Primary && firstSecondary < 0)
                    firstSecondary = i;
            }
            if (string.IsNullOrEmpty(keep) && preferSecondary && firstSecondary >= 0)
                pick = firstSecondary;
            if (cmb.Items.Count > 0)
                cmb.SelectedIndex = pick;
        }

        static string OtherMonitor(string device)
        {
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i].DeviceName != device)
                    return screens[i].DeviceName;
            }
            return device;
        }

        Screen SelectedScreen()
        {
            return ScreenOf(cmbMonitor);
        }

        Screen SelectedScreen2()
        {
            return ScreenOf(cmbMonitor2);
        }

        static Screen ScreenOf(ComboBox cmb)
        {
            MonitorItem item = cmb.SelectedItem as MonitorItem;
            if (item != null && item.Screen != null)
                return item.Screen;
            return Screen.PrimaryScreen;
        }

        void ShowBoard()
        {
            Screen sc = SelectedScreen();
            boardForm.TopMost = settings.BoardTopMost;
            boardForm.PlaceOnScreen(sc, settings.Fullscreen);
            if (!boardForm.Visible)
                boardForm.Show(this);
            boardForm.PlaceOnScreen(sc, settings.Fullscreen);
            boardForm.RefreshBoard();
            Activate();
            lblBoardState.Text = "Табло на " + sc.DeviceName;
            state.StatusText = "Табло выведено на монитор";
            lblStatus.Text = state.StatusText;
        }

        void HideBoard()
        {
            boardForm.Hide();
            lblBoardState.Text = "Табло скрыто";
            state.StatusText = "Табло скрыто";
            lblStatus.Text = state.StatusText;
        }

        void ShowRoster()
        {
            Screen sc = SelectedScreen2();
            rosterForm.TopMost = settings.BoardTopMost;
            rosterForm.PlaceOnScreen(sc, settings.Fullscreen2);
            if (!rosterForm.Visible)
                rosterForm.Show(this);
            rosterForm.PlaceOnScreen(sc, settings.Fullscreen2);
            rosterForm.RefreshBoard();
            Activate();
            lblRosterState.Text = "Составы на " + sc.DeviceName;
            state.StatusText = "Табло составов выведено на монитор";
            lblStatus.Text = state.StatusText;
        }

        void HideRoster()
        {
            rosterForm.Hide();
            lblRosterState.Text = "Составы скрыты";
            state.StatusText = "Составы скрыты";
            lblStatus.Text = state.StatusText;
        }

        void EditPlayers()
        {
            using (PlayersForm dlg = new PlayersForm(state))
                dlg.ShowDialog(this);
        }

        void ChangeSport(SportKind sport)
        {
            if (state.Sport == sport)
                return;
            if (state.HomeScore != 0 || state.AwayScore != 0 || state.HomeSets != 0 || state.AwaySets != 0)
            {
                DialogResult r = MessageBox.Show(this, "Сменить вид спорта и начать новый матч?", "Спортивное табло", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes)
                    return;
            }
            lock (stateGate)
            {
                PushUndo();
                state.ApplySportDefaults(sport, true);
            }
        }

        void NewMatch()
        {
            DialogResult r = MessageBox.Show(this, "Обнулить счёт, периоды и таймер?", "Новый матч", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes)
                return;
            lock (stateGate)
            {
                PushUndo();
                state.ResetMatch();
            }
        }

        void CheckForUpdates()
        {
            if (updateBusy)
                return;
            updateBusy = true;
            availableUpdate = null;
            if (btnUpdateApply != null)
                btnUpdateApply.Enabled = false;
            if (lblUpdate != null)
                lblUpdate.Text = "Проверяю обновления...";
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo info = AppUpdate.Check();
                try
                {
                    BeginInvoke(new Action(delegate { ShowUpdateResult(info); }));
                }
                catch { }
            });
        }

        void ShowUpdateResult(UpdateInfo info)
        {
            updateBusy = false;
            availableUpdate = info;
            if (lblUpdate != null)
                lblUpdate.Text = "Версия " + AppVersion.Current + ". " + info.Message;
            if (btnUpdateApply != null)
                btnUpdateApply.Enabled = info.Ok && info.HasUpdate && info.TaboloUrl.Length > 0;
        }

        void ApplyUpdate()
        {
            if (availableUpdate == null || !availableUpdate.HasUpdate || updateBusy)
                return;
            DialogResult answer = MessageBox.Show(this, "Скачать и установить версию " + availableUpdate.LatestVersion + "?", "Обновление", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;
            updateBusy = true;
            if (btnUpdateApply != null)
                btnUpdateApply.Enabled = false;
            if (lblUpdate != null)
                lblUpdate.Text = "Скачиваю обновление...";
            string url = availableUpdate.TaboloUrl;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string error = "";
                string downloaded = "";
                try
                {
                    downloaded = AppUpdate.DownloadUpdate(url, "Tabolo.exe");
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                try
                {
                    BeginInvoke(new Action(delegate { FinishTaboloDownload(downloaded, error); }));
                }
                catch { }
            });
        }

        void FinishTaboloDownload(string downloaded, string error)
        {
            updateBusy = false;
            if (error.Length > 0)
            {
                if (lblUpdate != null)
                    lblUpdate.Text = "Не удалось скачать обновление: " + error;
                if (btnUpdateApply != null)
                    btnUpdateApply.Enabled = true;
                MessageBox.Show(this, "Не удалось скачать обновление:\n" + error, "Обновление", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                string target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Tabolo.exe");
                AppUpdate.StartApply(downloaded, target);
                Close();
            }
            catch (Exception ex)
            {
                if (btnUpdateApply != null)
                    btnUpdateApply.Enabled = true;
                MessageBox.Show(this, "Не удалось запустить установку обновления:\n" + ex.Message, "Обновление", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void StartVmixServer()
        {
            try
            {
                vmix.Start(VmixScoreServer.DefaultPort);
                RefreshVmixInfo();
            }
            catch (Exception ex)
            {
                if (lblVmix != null)
                    lblVmix.Text = "Страница счёта для vMix не запущена: " + ex.Message;
            }
        }

        static string PreferredLanIp()
        {
            List<string> ips = NetLink.LocalIPv4();
            string fallback = "";
            for (int i = 0; i < ips.Count; i++)
            {
                string ip = ips[i];
                if (ip == "127.0.0.1" || ip.StartsWith("169.254."))
                    continue;
                if (ip.StartsWith("192.168."))
                    return ip;
                if (fallback.Length == 0)
                    fallback = ip;
            }
            return fallback;
        }

        void RefreshVmixInfo()
        {
            if (lblVmix == null)
                return;
            if (!vmix.Running)
            {
                lblVmix.Text = "Страница счёта для vMix не запущена";
                return;
            }
            string text = "Нижний счёт: " + vmix.LocalUrl + "\r\nПлашка слева: " + vmix.CornerUrl;
            string lan = PreferredLanIp();
            if (lan.Length > 0)
            {
                text += "\r\nДля vMix на другом компьютере:";
                text += "\r\n" + vmix.LanUrl(lan, "/vmix");
                text += "\r\n" + vmix.LanUrl(lan, "/vmix-corner");
            }
            lblVmix.Text = text;
        }

        void AddBrowserToVmix(string url, string okText)
        {
            if (!vmix.Running)
            {
                MessageBox.Show(this, "Сначала должна запуститься страница счёта.", "vMix", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                string value = "Browser|" + url;
                string api = "http://127.0.0.1:8088/api/?Function=AddInput&Value=" + Uri.EscapeDataString(value);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(api);
                req.Timeout = 3000;
                req.Method = "GET";
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    if ((int)resp.StatusCode < 200 || (int)resp.StatusCode >= 300)
                        throw new Exception("vMix ответил кодом " + ((int)resp.StatusCode).ToString());
                }
                lblStatus.Text = okText;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось добавить вход в vMix. Проверьте, что vMix запущен и Web Controller включён.\r\n" + ex.Message, "vMix", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        string BuildScoreJson()
        {
            lock (stateGate)
            {
                string meta = state.PeriodTitle();
                if (state.Sport == SportKind.Volleyball)
                    meta = meta + "   " + state.HomeSets.ToString() + ":" + state.AwaySets.ToString();
                else
                    meta = meta + "   " + ClockForVmix();
                StringBuilder sb = new StringBuilder();
                sb.Append("{");
                sb.Append("\"homeName\":\"").Append(JsonText(state.HomeName)).Append("\",");
                sb.Append("\"awayName\":\"").Append(JsonText(state.AwayName)).Append("\",");
                sb.Append("\"homeScore\":").Append(state.HomeScore.ToString()).Append(",");
                sb.Append("\"awayScore\":").Append(state.AwayScore.ToString()).Append(",");
                sb.Append("\"homeSets\":").Append(state.HomeSets.ToString()).Append(",");
                sb.Append("\"awaySets\":").Append(state.AwaySets.ToString()).Append(",");
                sb.Append("\"period\":").Append(state.Period.ToString()).Append(",");
                sb.Append("\"meta\":\"").Append(JsonText(meta)).Append("\",");
                sb.Append("\"homeColor\":\"").Append(ColorHtml(state.HomeColor)).Append("\",");
                sb.Append("\"awayColor\":\"").Append(ColorHtml(state.AwayColor)).Append("\"");
                sb.Append("}");
                return sb.ToString();
            }
        }

        string ClockForVmix()
        {
            if (state.Sport == SportKind.Volleyball && state.ClockMs <= 0 && !state.ClockRunning)
                return DateTime.Now.ToString("HH:mm");
            return state.FormatClock();
        }

        static string JsonText(string value)
        {
            if (value == null)
                return "";
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
        }

        static string ColorHtml(Color color)
        {
            return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
        }

        void StartServer()
        {
            try
            {
                server.Start(settings.Port);
                RefreshNetInfo();
            }
            catch (Exception ex)
            {
                lblNet.Text = "Порт недоступен: " + ex.Message;
            }
        }

        void ApplyPort()
        {
            int port;
            if (!int.TryParse(txtPort.Text.Trim(), out port) || port < 1 || port > 65535)
            {
                MessageBox.Show(this, "Укажите порт от 1 до 65535.", "Спортивное табло", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            settings.Port = port;
            StartServer();
            try { settings.Save(state); } catch { }
        }

        void RefreshNetInfo()
        {
            List<string> ips = NetLink.LocalIPv4();
            lblIps.Text = "IP для судей:\r\n" + string.Join("\r\n", ips.ToArray());
            if (server.Running)
                lblNet.Text = "Сервер слушает порт " + server.Port.ToString() + ".  Пультов: " + server.ClientCount.ToString();
            else
                lblNet.Text = "Сервер остановлен";
        }

        void OnRemoteCommand(string command)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke(new Action(delegate { ApplyJudgeCommand(command); }));
            }
            catch { }
        }

        void OnClientsChanged()
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    RefreshNetInfo();
                    BroadcastState();
                }));
            }
            catch { }
        }

        void ApplyJudgeCommand(string command)
        {
            if (string.IsNullOrEmpty(command))
                return;
            string[] parts = command.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return;
            string op = parts[0].ToUpperInvariant();
            lock (stateGate)
            {
                if (op != "HORN")
                    PushUndo();

                if (op == "POINT" && parts.Length >= 3)
                {
                    bool home = parts[1] == "home";
                    int pts;
                    if (int.TryParse(parts[2], out pts))
                        state.AddPoints(home, pts);
                }
                else if (op == "CLOCK" && parts.Length >= 2)
                {
                    if (parts[1] == "toggle")
                        ToggleClockUnlocked();
                    else if (parts[1] == "reset")
                    {
                        state.ResetClock();
                        state.Notify();
                    }
                    else if (parts[1] == "set" && parts.Length >= 3)
                    {
                        int ms;
                        if (int.TryParse(parts[2], out ms))
                        {
                            state.ClockMs = Math.Max(0, ms);
                            state.Notify();
                        }
                    }
                }
                else if (op == "TIMEOUT" && parts.Length >= 2)
                {
                    if (parts.Length >= 3 && parts[2] == "back")
                        state.RestoreTimeout(parts[1] == "home");
                    else
                    {
                        state.UseTimeout(parts[1] == "home");
                        MaybeBeep();
                    }
                }
                else if (op == "SUB" && parts.Length >= 3)
                {
                    int delta;
                    if (int.TryParse(parts[2], out delta))
                        state.AddSub(parts[1] == "home", delta);
                }
                else if (op == "FOUL" && parts.Length >= 3)
                {
                    int delta;
                    if (int.TryParse(parts[2], out delta))
                        state.AddFoul(parts[1] == "home", delta);
                }
                else if (op == "SERVE" && parts.Length >= 2)
                {
                    state.HomeServe = parts[1] == "home";
                    state.Notify();
                }
                else if (op == "POSS")
                {
                    state.PossessionHome = !state.PossessionHome;
                    state.Notify();
                }
                else if (op == "NEXT")
                {
                    state.NextPeriod();
                    MaybeBeep();
                }
                else if (op == "UNDO")
                {
                    UndoUnlocked();
                }
                else if (op == "NEW")
                {
                    state.ResetMatch();
                }
                else if (op == "SHOT" && parts.Length >= 2)
                {
                    int ms;
                    if (int.TryParse(parts[1], out ms))
                    {
                        state.ShotClockMs = Math.Max(0, ms);
                        state.ShotClockRunning = state.ClockRunning;
                        state.Notify();
                    }
                }
                else if (op == "SWAP")
                {
                    state.SwapSides();
                    SyncTeamFields();
                }
                else if (op == "SETS" && parts.Length >= 3)
                {
                    int delta;
                    if (int.TryParse(parts[2], out delta))
                    {
                        if (state.Sport == SportKind.Volleyball && delta > 0)
                            state.AwardVolleyballSet(parts[1] == "home");
                        else
                        {
                            if (parts[1] == "home") state.HomeSets = Math.Max(0, state.HomeSets + delta);
                            else state.AwaySets = Math.Max(0, state.AwaySets + delta);
                            state.Notify();
                        }
                    }
                }
                else if (op == "HORN")
                {
                    Horn();
                }
            }
        }

        void ToggleClockUnlocked()
        {
            if (state.Sport != SportKind.Volleyball && state.ClockMs <= 0 && state.ClockCountDown)
                return;
            state.ClockRunning = !state.ClockRunning;
            if (state.Sport == SportKind.Basketball && state.ShowShotClock)
                state.ShotClockRunning = state.ClockRunning && state.ShotClockMs > 0;
            if (state.Sport == SportKind.Volleyball)
                state.ClockCountDown = false;
            lastTick = DateTime.UtcNow;
            state.StatusText = state.ClockRunning ? "Таймер запущен" : "Таймер остановлен";
            state.Notify();
        }

        void PushUndo()
        {
            undo.Add(state.Clone());
            if (undo.Count > 80)
                undo.RemoveAt(0);
        }

        void UndoUnlocked()
        {
            if (undo.Count == 0)
                return;
            MatchState prev = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            state.CopyFrom(prev);
            state.ClockRunning = false;
            state.ShotClockRunning = false;
            SyncTeamFields();
            state.StatusText = "Отмена действия";
            state.Notify();
        }

        void SyncTeamFields()
        {
            uiBusy = true;
            txtHome.Text = state.HomeName;
            txtAway.Text = state.AwayName;
            txtHomeShort.Text = state.HomeShort;
            txtAwayShort.Text = state.AwayShort;
            txtTournament.Text = state.Tournament;
            pnlHomeColor.BackColor = state.HomeColor;
            pnlAwayColor.BackColor = state.AwayColor;
            uiBusy = false;
        }

        void PickColor(bool home)
        {
            ColorDialog dlg = new ColorDialog();
            dlg.Color = home ? state.HomeColor : state.AwayColor;
            dlg.FullOpen = true;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                if (home) state.HomeColor = dlg.Color;
                else state.AwayColor = dlg.Color;
                pnlHomeColor.BackColor = state.HomeColor;
                pnlAwayColor.BackColor = state.AwayColor;
                state.Notify();
            }
        }

        void PickBackground()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp|Все файлы|*.*";
            dlg.Title = "Фон табло";
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                string ext = Path.GetExtension(dlg.FileName);
                if (string.IsNullOrEmpty(ext)) ext = ".jpg";
                string dest = Path.Combine(AppSettings.DirPath(), "background" + ext.ToLowerInvariant());
                File.Copy(dlg.FileName, dest, true);
                state.BackgroundPath = dest;
                state.Notify();
                RefreshBackgroundLabel();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось сохранить фон:\n" + ex.Message, "Спортивное табло", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void RefreshBackgroundLabel()
        {
            if (lblBackground == null) return;
            if (string.IsNullOrEmpty(state.BackgroundPath))
                lblBackground.Text = "Сейчас: фон ПУРСПОРТ";
            else
                lblBackground.Text = "Сейчас: " + Path.GetFileName(state.BackgroundPath);
        }

        void PickTournamentLogo()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Все файлы|*.*";
            dlg.Title = "Логотип турнира";
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                string ext = Path.GetExtension(dlg.FileName);
                if (string.IsNullOrEmpty(ext)) ext = ".png";
                string dest = Path.Combine(AppSettings.DirPath(), "tournament-logo" + ext.ToLowerInvariant());
                File.Copy(dlg.FileName, dest, true);
                state.TournamentLogoPath = dest;
                state.Notify();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось сохранить логотип турнира:\n" + ex.Message, "Спортивное табло", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void PickLogo(bool home)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Все файлы|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                if (home) state.HomeLogoPath = dlg.FileName;
                else state.AwayLogoPath = dlg.FileName;
                state.Notify();
            }
        }

        void OnTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            int elapsed = (int)(now - lastTick).TotalMilliseconds;
            lastTick = now;
            if (elapsed < 0) elapsed = 0;
            if (elapsed > 500) elapsed = 500;
            int beforeClock = state.ClockMs;
            int beforeShot = state.ShotClockMs;
            bool clockWas = state.ClockRunning;
            bool shotWas = state.ShotClockRunning;
            bool clockChanged;
            lock (stateGate)
                clockChanged = state.AdvanceClock(elapsed);
            if (clockChanged)
            {
                RefreshUi();
                if (!boardForm.AnimationActive)
                {
                    preview.Invalidate();
                    rosterPreview.Invalidate();
                }
                if (boardForm.Visible && !boardForm.AnimationActive)
                    boardForm.RefreshBoard();
                if (rosterForm.Visible && !boardForm.AnimationActive)
                    rosterForm.RefreshBoard();
                if (!boardForm.AnimationActive)
                    lastBoardPaint = now;
            }
            else if ((now - lastBoardPaint).TotalMilliseconds >= 1000)
            {
                if (!boardForm.AnimationActive)
                {
                    preview.Invalidate();
                    rosterPreview.Invalidate();
                }
                if (boardForm.Visible && !boardForm.AnimationActive)
                    boardForm.RefreshBoard();
                if (rosterForm.Visible && !boardForm.AnimationActive)
                    rosterForm.RefreshBoard();
                if (!boardForm.AnimationActive)
                    lastBoardPaint = now;
            }
            if (boardAnimWas && !boardForm.AnimationActive)
            {
                preview.Invalidate();
                rosterPreview.Invalidate();
                if (boardForm.Visible)
                    boardForm.RefreshBoard();
                if (rosterForm.Visible)
                    rosterForm.RefreshBoard();
                lastBoardPaint = now;
            }
            boardAnimWas = boardForm.AnimationActive;
            if (clockWas && !state.ClockRunning && beforeClock > 0 && state.ClockMs == 0)
            {
                if (!soundArmedClock)
                {
                    Horn();
                    soundArmedClock = true;
                }
            }
            else
                soundArmedClock = false;
            if (shotWas && !state.ShotClockRunning && beforeShot > 0 && state.ShotClockMs == 0)
            {
                if (!soundArmedShot)
                {
                    MaybeBeep();
                    soundArmedShot = true;
                }
            }
            else
                soundArmedShot = false;

            if ((state.ClockRunning || state.ShotClockRunning) && (now - lastBroadcast).TotalMilliseconds >= 100)
            {
                BroadcastState();
                lastBroadcast = now;
            }
            if ((now - lastSave).TotalSeconds >= 5)
            {
                try { settings.Save(state); } catch { }
                lastSave = now;
            }
        }

        void OnStateChanged(object sender, EventArgs e)
        {
            if (boardForm.Visible)
                boardForm.PaintBoard();
            if (rosterForm.Visible && !boardForm.AnimationActive)
                rosterForm.RefreshBoard();
            RefreshUi();
            if (!boardForm.AnimationActive)
            {
                preview.Invalidate();
                rosterPreview.Invalidate();
            }
            BroadcastState();
        }

        void BroadcastState()
        {
            if (!server.Running)
                return;
            try { server.Broadcast("STATE\n" + StateCodec.Encode(state)); }
            catch { }
        }

        void RefreshUi()
        {
            uiBusy = true;
            string mid = state.Sport == SportKind.Volleyball
                ? "партии " + state.HomeSets.ToString() + " : " + state.AwaySets.ToString()
                : state.FormatClock();
            lblLive.Text = state.HomeScore.ToString() + "  :  " + state.AwayScore.ToString() + "    " + mid;
            lblStatus.Text = state.StatusText;
            pnlVolley.Visible = state.Sport == SportKind.Volleyball;
            pnlBasket.Visible = state.Sport == SportKind.Basketball;
            pnlFutsal.Visible = state.Sport == SportKind.Futsal;
            if (chkShot != null)
                chkShot.Checked = state.ShowShotClock;
            PaintSportButton(btnSportVb, state.Sport == SportKind.Volleyball);
            PaintSportButton(btnSportBk, state.Sport == SportKind.Basketball);
            PaintSportButton(btnSportFs, state.Sport == SportKind.Futsal);
            RefreshBackgroundLabel();
            RefreshLogoButtons();
            uiBusy = false;
        }

        void RefreshLogoButtons()
        {
            if (btnLogoH != null)
            {
                btnLogoH.Text = "Логотип " + TeamButtonName(state.HomeName, "Хозяева");
                btnLogoH.AutoEllipsis = true;
            }
            if (btnLogoA != null)
            {
                btnLogoA.Text = "Логотип " + TeamButtonName(state.AwayName, "Гости");
                btnLogoA.AutoEllipsis = true;
            }
        }

        static string TeamButtonName(string name, string fallback)
        {
            if (name == null)
                return fallback;
            string trim = name.Trim();
            return trim.Length == 0 ? fallback : trim;
        }

        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (settingsWheel != null)
                Application.RemoveMessageFilter(settingsWheel);
            tick.Stop();
            server.Stop();
            vmix.Stop();
            try { settings.Save(state); } catch { }
            boardForm.AllowClose = true;
            boardForm.Close();
            rosterForm.AllowClose = true;
            rosterForm.Close();
        }

        void Horn()
        {
            if (!settings.SoundEnabled)
                return;
            try
            {
                SirenPlayer.Play();
            }
            catch { }
        }

        void MaybeBeep()
        {
            if (!settings.SoundEnabled)
                return;
            try { Console.Beep(980, 160); }
            catch { }
        }

        static decimal Clamp(int v, int min, int max)
        {
            if (v < min) v = min;
            if (v > max) v = max;
            return v;
        }

        Panel MakePanel(DockStyle dock, int size, Color back)
        {
            Panel p = new Panel();
            p.Dock = dock;
            p.BackColor = back;
            if (dock == DockStyle.Top || dock == DockStyle.Bottom)
                p.Height = size;
            else
                p.Width = size;
            return p;
        }

        Panel MakeCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = Card;
            return p;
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
            b.ForeColor = TextMain;
            b.Cursor = Cursors.Hand;
            return b;
        }

        Button MakeSportButton(string text, int x, int y)
        {
            Button b = MakeButton(text, x, y, 140, 40, CardAlt);
            b.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            return b;
        }

        void PaintSportButton(Button b, bool active)
        {
            b.BackColor = active ? Accent : CardAlt;
            b.ForeColor = active ? Color.FromArgb(20, 20, 20) : TextMain;
        }

        Panel MakeColorPanel(int x, int y, Color color)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(44, 26);
            p.BackColor = color;
            p.BorderStyle = BorderStyle.FixedSingle;
            p.Cursor = Cursors.Hand;
            return p;
        }

        CheckBox MakeCheck(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Location = new Point(x, y);
            c.AutoSize = true;
            c.ForeColor = TextMain;
            c.BackColor = Color.Transparent;
            return c;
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

        sealed class MonitorItem
        {
            public string DeviceName;
            public string Title;
            public Screen Screen;
            public override string ToString()
            {
                return Title;
            }
        }
    }
}
