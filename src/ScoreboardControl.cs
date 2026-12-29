using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class ScoreboardControl : Control
    {
        readonly MatchState state;
        Image homeLogo;
        Image awayLogo;
        Image background;
        Image tournamentLogo;
        string homeLogoLoaded;
        string awayLogoLoaded;
        string backgroundLoaded;
        string tournamentLogoLoaded;
        readonly FontFamily displayFamily;
        readonly FontFamily uiFamily;
        readonly FontFamily clockFamily;
        readonly Timer scoreAnimTimer;
        Bitmap backgroundFrame;
        string backgroundFrameKey;
        Bitmap animBase;
        Bitmap homeLogoScaled;
        Bitmap awayLogoScaled;
        Bitmap tournamentLogoScaled;
        float homeLogoScaledSize;
        float awayLogoScaledSize;
        float tournamentLogoScaledSize;
        bool scoreAnimPaint;
        bool skipScoreDraw;
        bool scoreAnimPending;
        bool scorePrimed;
        bool scoreAnimationEnabled = true;
        bool animHold;
        ScoreAnimPlan mainPlan;
        ScoreAnimPlan setPlan;

        public bool ScoreAnimationActive
        {
            get { return scoreAnimPending || (scoreAnimTimer != null && scoreAnimTimer.Enabled); }
        }

        public bool ScoreAnimationEnabled
        {
            get { return scoreAnimationEnabled; }
            set { scoreAnimationEnabled = value; }
        }
        int scoreSport;
        int scorePeriod;
        int homeFrom;
        int homeTo;
        int awayFrom;
        int awayTo;
        DateTime scoreAnimStart;
        float scoreAnimFrame;
        const int ScoreAnimMs = 900;

        static readonly Color BoardBlue = Color.FromArgb(16, 58, 196);
        static readonly Color BoardDeep = Color.FromArgb(10, 36, 140);
        static readonly Color AccentRed = Color.FromArgb(226, 28, 36);
        static readonly Color AccentCyan = Color.FromArgb(46, 196, 255);
        static readonly Color AccentIce = Color.FromArgb(150, 220, 255);

        public ScoreboardControl(MatchState state)
        {
            this.state = state;
            displayFamily = FindFamily(new string[] { "Arial Black", "Segoe UI Black", "Arial" });
            uiFamily = FindFamily(new string[] { "Arial Black", "Segoe UI Black", "Arial" });
            clockFamily = FindFamily(new string[] { "Bahnschrift SemiBold", "Bahnschrift", "Arial Black", "Arial" });
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = BoardBlue;
            homeLogoLoaded = "";
            awayLogoLoaded = "";
            backgroundLoaded = "";
            tournamentLogoLoaded = "";
            scoreAnimTimer = new Timer();
            scoreAnimTimer.Interval = 10;
            scoreAnimTimer.Tick += OnScoreAnimTick;
        }

        void OnScoreAnimTick(object sender, EventArgs e)
        {
            if (ScoreAnimProgress() >= 1f)
            {
                homeFrom = homeTo;
                awayFrom = awayTo;
                scoreAnimTimer.Stop();
            }
            scoreAnimPaint = true;
            Invalidate();
            Update();
            scoreAnimPaint = false;
        }

        void SyncScoreAnim()
        {
            int sport = (int)state.Sport;
            if (!scoreAnimationEnabled)
            {
                homeFrom = homeTo = state.HomeScore;
                awayFrom = awayTo = state.AwayScore;
                scoreSport = sport;
                scorePeriod = state.Period;
                scorePrimed = true;
                scoreAnimPending = false;
                scoreAnimTimer.Stop();
                return;
            }
            if (!scorePrimed || sport != scoreSport || state.Period != scorePeriod)
            {
                homeFrom = homeTo = state.HomeScore;
                awayFrom = awayTo = state.AwayScore;
                scoreSport = sport;
                scorePeriod = state.Period;
                scorePrimed = true;
                scoreAnimPending = false;
                scoreAnimTimer.Stop();
                return;
            }
            if (state.HomeScore == homeTo && state.AwayScore == awayTo)
                return;
            homeFrom = homeTo;
            awayFrom = awayTo;
            homeTo = state.HomeScore;
            awayTo = state.AwayScore;
            scoreAnimPending = true;
            scoreAnimStart = DateTime.UtcNow;
            scoreAnimTimer.Stop();
        }

        float ScoreAnimProgress()
        {
            if (scoreAnimPending)
                return 0f;
            if (homeFrom == homeTo && awayFrom == awayTo)
                return 1f;
            double ms = (DateTime.UtcNow - scoreAnimStart).TotalMilliseconds;
            if (ms <= 0) return 0f;
            if (ms >= ScoreAnimMs) return 1f;
            return (float)(ms / ScoreAnimMs);
        }

        static float EaseOut(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        static FontFamily FindFamily(string[] names)
        {
            FontFamily[] all = FontFamily.Families;
            for (int i = 0; i < names.Length; i++)
            {
                for (int j = 0; j < all.Length; j++)
                {
                    if (string.Equals(all[j].Name, names[i], StringComparison.OrdinalIgnoreCase))
                        return all[j];
                }
            }
            return FontFamily.GenericSansSerif;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(BoardBlue);

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 40 || h < 40)
                return;

            float sx = w / 1920f;
            float sy = h / 1080f;
            float s = Math.Min(sx, sy);

            EnsureLogos();
            EnsureBackground();
            EnsureTournamentLogo();
            SyncScoreAnim();
            scoreAnimFrame = ScoreAnimProgress();

            if (ScoreAnimating() || (animHold && AnimBaseReady(w, h)))
            {
                if (!scoreAnimPaint || !AnimBaseReady(w, h))
                {
                    BuildAnimBase(w, h, sx, sy, s);
                    PrepareScorePlans(g, w, h, sx, sy, s);
                    animHold = true;
                }
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImageUnscaled(animBase, 0, 0);
                if (ScoreAnimating())
                    DrawPreparedScores(g, scoreAnimFrame);
                else
                    DrawSettledScores(g, w, h, sx, sy, s);
                if (scoreAnimPending)
                {
                    scoreAnimPending = false;
                    scoreAnimStart = DateTime.UtcNow;
                    if (!scoreAnimTimer.Enabled)
                        scoreAnimTimer.Start();
                }
                if (!ScoreAnimating())
                    animHold = false;
                return;
            }

            animHold = false;
            DropAnimBase();
            DrawBoard(g, w, h, sx, sy, s);
        }

        bool ScoreAnimating()
        {
            return scoreAnimFrame < 1f && (homeFrom != homeTo || awayFrom != awayTo);
        }

        bool AnimBaseReady(int w, int h)
        {
            return animBase != null && animBase.Width == w && animBase.Height == h;
        }

        void DropAnimBase()
        {
            if (animBase != null)
            {
                animBase.Dispose();
                animBase = null;
            }
            DropScorePlans();
        }

        void DropScorePlans()
        {
            if (mainPlan != null) { mainPlan.Dispose(); mainPlan = null; }
            if (setPlan != null) { setPlan.Dispose(); setPlan = null; }
        }

        void PrepareScorePlans(Graphics g, int w, int h, float sx, float sy, float s)
        {
            DropScorePlans();
            if (state.Sport != SportKind.Volleyball)
                return;
            mainPlan = PreparePair(g, VolleyScoreRect(sx, sy), 288 * s);
            bool home = state.Period <= 2;
            float x = home ? 70 * sx : w - 430 * sx;
            int start = home ? 0 : 2;
            float rowH = 64 * sy;
            float numW = 46 * sx;
            float rowW = 300 * sx;
            float barX = home ? x + numW : x;
            int index = state.Period - 1;
            float ry = 680 * sy + (index - start) * (rowH + 18 * sy);
            setPlan = PreparePair(g, new RectangleF(barX + 12 * sx, ry, rowW - 24 * sx, rowH), 34 * s);
        }

        void DrawPreparedScores(Graphics g, float t)
        {
            if (state.Sport == SportKind.Volleyball)
            {
                DrawPlan(g, mainPlan, t);
                DrawPlan(g, setPlan, t);
                return;
            }
            DrawAnimatedScores(g, ClientSize.Width, ClientSize.Height, ClientSize.Width / 1920f, ClientSize.Height / 1080f, Math.Min(ClientSize.Width / 1920f, ClientSize.Height / 1080f));
        }

        void DrawSettledScores(Graphics g, int w, int h, float sx, float sy, float s)
        {
            if (state.Sport == SportKind.Volleyball)
            {
                string score = homeTo.ToString() + ":" + awayTo.ToString();
                DrawFit(g, score, displayFamily, FontStyle.Bold, 288 * s, Color.White,
                    VolleyScoreRect(sx, sy), StringAlignment.Center);
                DrawLiveSetScores(g, true, 70 * sx, 680 * sy, sx, sy, s);
                DrawLiveSetScores(g, false, w - 430 * sx, 680 * sy, sx, sy, s);
                return;
            }
            DrawAnimatedScores(g, w, h, sx, sy, s);
        }

        void DrawPlan(Graphics g, ScoreAnimPlan plan, float t)
        {
            if (plan == null)
                return;
            if (plan.StaticLayer != null)
                g.DrawImageUnscaled(plan.StaticLayer, plan.StaticDest.X, plan.StaticDest.Y);
            float ease = EaseOut(t);
            for (int i = 0; i < plan.Rolls.Length; i++)
            {
                RollSprite roll = plan.Rolls[i];
                GraphicsState st = g.Save();
                g.SetClip(roll.Band);
                float shift = roll.Dir * ease * roll.Travel;
                if (roll.From != null)
                    g.DrawImageUnscaled(roll.From, roll.Band.X, (int)Math.Round(roll.Band.Y - shift));
                if (roll.To != null)
                    g.DrawImageUnscaled(roll.To, roll.Band.X, (int)Math.Round(roll.Band.Y + roll.Dir * (1f - ease) * roll.Travel));
                g.Restore(st);
            }
        }

        void BuildAnimBase(int w, int h, float sx, float sy, float s)
        {
            DropAnimBase();
            animBase = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics bg = Graphics.FromImage(animBase))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bg.TextRenderingHint = TextRenderingHint.AntiAlias;
                bg.Clear(BoardBlue);
                skipScoreDraw = true;
                try
                {
                    DrawBoard(bg, w, h, sx, sy, s);
                }
                finally
                {
                    skipScoreDraw = false;
                }
            }
        }

        void DrawBoard(Graphics g, int w, int h, float sx, float sy, float s)
        {
            DrawBackground(g, w, h, sx, sy);

            string title = state.Tournament == null ? "" : state.Tournament.Trim();
            if (title.Length > 0)
                DrawFit(g, title.ToUpperInvariant(), uiFamily, FontStyle.Bold, 34 * s, Color.White,
                    new RectangleF(560 * sx, 22 * sy, 800 * sx, 46 * sy), StringAlignment.Center);

            if (state.Sport == SportKind.Volleyball)
                DrawVolleyball(g, w, h, sx, sy, s);
            else if (state.Sport == SportKind.Basketball)
                DrawBasketball(g, w, h, sx, sy, s);
            else
                DrawFutsal(g, w, h, sx, sy, s);
        }

        void DrawAnimatedScores(Graphics g, int w, int h, float sx, float sy, float s)
        {
            if (state.Sport == SportKind.Volleyball)
            {
                DrawVolleyScore(g, VolleyScoreRect(sx, sy), 288 * s);
                DrawLiveSetScores(g, true, 70 * sx, 680 * sy, sx, sy, s);
                DrawLiveSetScores(g, false, w - 430 * sx, 680 * sy, sx, sy, s);
            }
            else if (state.Sport == SportKind.Basketball)
            {
                DrawSideScore(g, true, new RectangleF(280 * sx, 286 * sy, 400 * sx, 228 * sy), 216 * s);
                DrawSideScore(g, false, new RectangleF(1240 * sx, 286 * sy, 400 * sx, 228 * sy), 216 * s);
            }
            else
            {
                DrawSideScore(g, true, new RectangleF(280 * sx, 286 * sy, 400 * sx, 236 * sy), 224 * s);
                DrawSideScore(g, false, new RectangleF(1240 * sx, 286 * sy, 400 * sx, 236 * sy), 224 * s);
            }
        }

        void DrawLiveSetScores(Graphics g, bool home, float x, float y, float sx, float sy, float s)
        {
            int start = home ? 0 : 2;
            int end = home ? 2 : 4;
            float rowH = 64 * sy;
            float numW = 46 * sx;
            float rowW = 300 * sx;
            float barX = home ? x + numW : x;
            for (int i = start; i < end; i++)
            {
                int setNo = i + 1;
                if (setNo != state.Period || state.MatchOver)
                    continue;
                float ry = y + (i - start) * (rowH + 18 * sy);
                RectangleF row = new RectangleF(barX, ry, rowW, rowH);
                GraphicsState st = g.Save();
                g.SetClip(row);
                DrawLiveSetScore(g, new RectangleF(barX + 12 * sx, ry, rowW - 24 * sx, rowH), 34 * s);
                g.Restore(st);
            }
        }

        void DrawBackground(Graphics g, int w, int h, float sx, float sy)
        {
            EnsureBackgroundFrame(w, h);
            if (backgroundFrame != null)
            {
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImageUnscaled(backgroundFrame, 0, 0);
                g.InterpolationMode = old;
                return;
            }
            PaintBackground(g, w, h);
        }

        void EnsureBackgroundFrame(int w, int h)
        {
            string key = (backgroundLoaded == null ? "" : backgroundLoaded) + "|" + w.ToString() + "x" + h.ToString();
            if (backgroundFrame != null && backgroundFrameKey == key && backgroundFrame.Width == w && backgroundFrame.Height == h)
                return;
            if (backgroundFrame != null)
            {
                backgroundFrame.Dispose();
                backgroundFrame = null;
            }
            backgroundFrameKey = key;
            backgroundFrame = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics bg = Graphics.FromImage(backgroundFrame))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bg.Clear(BoardBlue);
                PaintBackground(bg, w, h);
            }
        }

        void PaintBackground(Graphics g, int w, int h)
        {
            if (background != null)
            {
                float scale = Math.Max(w / (float)background.Width, h / (float)background.Height);
                float dw = background.Width * scale;
                float dh = background.Height * scale;
                g.DrawImage(background, (w - dw) / 2f, (h - dh) / 2f, dw, dh);
                using (SolidBrush dim = new SolidBrush(Color.FromArgb(58, 2, 12, 36)))
                    g.FillRectangle(dim, 0, 0, w, h);
            }
            else
            {
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(22, 78, 214), BoardDeep, 90f))
                    g.FillRectangle(br, 0, 0, w, h);
            }
        }

        void DrawVolleyball(Graphics g, int w, int h, float sx, float sy, float s)
        {
            DrawTeamHeader(g, true, sx, sy, s);
            DrawTeamHeader(g, false, sx, sy, s);
            DrawLogoBadge(g, true, 420 * sx, 400 * sy, 150 * s);
            DrawLogoBadge(g, false, w - 420 * sx, 400 * sy, 150 * s);

            DrawFit(g, "ПАРТИЯ", uiFamily, FontStyle.Bold | FontStyle.Italic, 26 * s, Color.White,
                new RectangleF(760 * sx, 188 * sy, 400 * sx, 30 * sy), StringAlignment.Center);
            DrawFit(g, state.Period.ToString(), displayFamily, FontStyle.Bold, 48 * s, Color.White,
                new RectangleF(850 * sx, 216 * sy, 220 * sx, 52 * sy), StringAlignment.Center);
            DrawServeTriangle(g, 800 * sx, 242 * sy, 58 * s, true, state.HomeServe);
            DrawServeTriangle(g, 1120 * sx, 242 * sy, 58 * s, false, !state.HomeServe);

            DrawVolleyScore(g, VolleyScoreRect(sx, sy), 288 * s);

            if (state.MatchOver)
            {
                DrawFit(g, "МАТЧ ОКОНЧЕН", uiFamily, FontStyle.Bold, 24 * s, Color.White,
                    new RectangleF(660 * sx, 68 * sy, 600 * sx, 28 * sy), StringAlignment.Center);
            }

            DrawSubCircles(g, true, 240 * sx, 556 * sy, 32 * s, 14 * sx);
            DrawSubCircles(g, false, w - 240 * sx, 556 * sy, 32 * s, 14 * sx);
            DrawClockBox(g, w, sx, sy, s, 536 * sy);

            DrawSetColumn(g, true, 70 * sx, 680 * sy, sx, sy, s);
            DrawSetColumn(g, false, w - 430 * sx, 680 * sy, sx, sy, s);

            DrawFit(g, "ТАЙМ-АУТЫ  " + state.HomeTimeouts.ToString(), uiFamily, FontStyle.Bold, 28 * s, Color.White,
                new RectangleF(148 * sx, 860 * sy, 420 * sx, 42 * sy), StringAlignment.Near);
            DrawFit(g, state.AwayTimeouts.ToString() + "  ТАЙМ-АУТЫ", uiFamily, FontStyle.Bold, 28 * s, Color.White,
                new RectangleF(w - 578 * sx, 860 * sy, 420 * sx, 42 * sy), StringAlignment.Far);

            DrawFit(g, state.HomeSets.ToString(), displayFamily, FontStyle.Bold, 128 * s, Color.White,
                new RectangleF(560 * sx, 710 * sy, 200 * sx, 164 * sy), StringAlignment.Center);
            DrawFit(g, state.AwaySets.ToString(), displayFamily, FontStyle.Bold, 128 * s, Color.White,
                new RectangleF(1160 * sx, 710 * sy, 200 * sx, 164 * sy), StringAlignment.Center);
            DrawTournamentLogo(g, w / 2f, 812 * sy, 340 * s);
        }

        void DrawBasketball(Graphics g, int w, int h, float sx, float sy, float s)
        {
            DrawTeamHeader(g, true, sx, sy, s);
            DrawTeamHeader(g, false, sx, sy, s);
            DrawLogoBadge(g, true, 270 * sx, 390 * sy, 136 * s);
            DrawLogoBadge(g, false, w - 270 * sx, 390 * sy, 136 * s);

            DrawFit(g, state.PeriodTitle(), uiFamily, FontStyle.Bold, 30 * s, Color.White,
                new RectangleF(680 * sx, 216 * sy, 560 * sx, 40 * sy), StringAlignment.Center);

            DrawSideScore(g, true, new RectangleF(280 * sx, 286 * sy, 400 * sx, 228 * sy), 216 * s);
            DrawSideScore(g, false, new RectangleF(1240 * sx, 286 * sy, 400 * sx, 228 * sy), 216 * s);

            Color clockColor = state.ClockMs <= 60000 && state.ClockCountDown ? Color.FromArgb(255, 120, 120) : Color.White;
            DrawFit(g, state.FormatClock(), displayFamily, FontStyle.Bold, 108 * s, clockColor,
                new RectangleF(680 * sx, 310 * sy, 560 * sx, 150 * sy), StringAlignment.Center);

            if (state.ShowShotClock)
                DrawClockBoxText(g, w, sx, sy, s, 530 * sy, "АТАКА", state.FormatShotClock());
            else
                DrawClockBox(g, w, sx, sy, s, 530 * sy);

            DrawFoulRow(g, true, 80 * sx, 590 * sy, 38 * s, 14 * sx);
            DrawFoulRow(g, false, w - 80 * sx, 590 * sy, 38 * s, 14 * sx);

            string poss = state.PossessionHome ? "ВЛАДЕНИЕ  ◀" : "▶  ВЛАДЕНИЕ";
            DrawFit(g, poss, uiFamily, FontStyle.Bold, 26 * s, AccentIce,
                new RectangleF(700 * sx, 660 * sy, 520 * sx, 40 * sy), StringAlignment.Center);

            DrawFit(g, "ТАЙМ-АУТЫ  " + state.HomeTimeouts.ToString(), uiFamily, FontStyle.Bold, 28 * s, Color.White,
                new RectangleF(158 * sx, 820 * sy, 460 * sx, 42 * sy), StringAlignment.Near);
            DrawFit(g, state.AwayTimeouts.ToString() + "  ТАЙМ-АУТЫ", uiFamily, FontStyle.Bold, 28 * s, Color.White,
                new RectangleF(w - 628 * sx, 820 * sy, 460 * sx, 42 * sy), StringAlignment.Far);
            DrawTournamentLogo(g, w / 2f, 880 * sy, 280 * s);
        }

        void DrawFutsal(Graphics g, int w, int h, float sx, float sy, float s)
        {
            DrawTeamHeader(g, true, sx, sy, s);
            DrawTeamHeader(g, false, sx, sy, s);
            DrawLogoBadge(g, true, 270 * sx, 390 * sy, 136 * s);
            DrawLogoBadge(g, false, w - 270 * sx, 390 * sy, 136 * s);

            DrawFit(g, state.PeriodTitle(), uiFamily, FontStyle.Bold, 30 * s, Color.White,
                new RectangleF(680 * sx, 216 * sy, 560 * sx, 40 * sy), StringAlignment.Center);

            DrawSideScore(g, true, new RectangleF(280 * sx, 286 * sy, 400 * sx, 236 * sy), 224 * s);
            DrawSideScore(g, false, new RectangleF(1240 * sx, 286 * sy, 400 * sx, 236 * sy), 224 * s);

            Color clockColor = state.ClockMs <= 60000 ? Color.FromArgb(255, 120, 120) : Color.White;
            DrawFit(g, state.FormatClock(), displayFamily, FontStyle.Bold, 108 * s, clockColor,
                new RectangleF(680 * sx, 310 * sy, 560 * sx, 150 * sy), StringAlignment.Center);

            DrawClockBox(g, w, sx, sy, s, 530 * sy);
            DrawFoulRow(g, true, 80 * sx, 600 * sy, 42 * s, 16 * sx);
            DrawFoulRow(g, false, w - 80 * sx, 600 * sy, 42 * s, 16 * sx);

            DrawFit(g, "ТАЙМ-АУТЫ  " + state.HomeTimeouts.ToString(), uiFamily, FontStyle.Bold, 28 * s, Color.White,
                new RectangleF(158 * sx, 820 * sy, 460 * sx, 42 * sy), StringAlignment.Near);
            DrawFit(g, state.AwayTimeouts.ToString() + "  ТАЙМ-АУТЫ", uiFamily, FontStyle.Bold, 28 * s, Color.White,
                new RectangleF(w - 628 * sx, 820 * sy, 460 * sx, 42 * sy), StringAlignment.Far);
            DrawFit(g, "5 ФОЛОВ = ШТРАФНОЙ", uiFamily, FontStyle.Bold, 22 * s, AccentIce,
                new RectangleF(700 * sx, 730 * sy, 520 * sx, 36 * sy), StringAlignment.Center);
            DrawTournamentLogo(g, w / 2f, 890 * sy, 280 * s);
        }

        void DrawTeamHeader(Graphics g, bool home, float sx, float sy, float s)
        {
            string name = (home ? state.HomeName : state.AwayName).ToUpperInvariant();
            string sub = (home ? state.HomeShort : state.AwayShort).ToUpperInvariant();
            float x = home ? 64 * sx : 1920 * sx - 684 * sx;
            StringAlignment align = home ? StringAlignment.Near : StringAlignment.Far;
            Color teamColor = home ? state.HomeColor : state.AwayColor;
            float barW = 16 * sx;
            float barGap = 12 * sx;
            float nameY = 176 * sy;
            float nameH = 68 * sy;
            float shortY = 244 * sy;
            float shortH = 36 * sy;
            float blockH = shortY + shortH - nameY;
            RectangleF nameRect = home
                ? new RectangleF(x + barW + barGap, nameY, 620 * sx - barW - barGap, nameH)
                : new RectangleF(x, nameY, 620 * sx - barW - barGap, nameH);
            RectangleF shortRect = home
                ? new RectangleF(nameRect.X, shortY, nameRect.Width, shortH)
                : new RectangleF(nameRect.X, shortY, nameRect.Width, shortH);
            FontStyle nameStyle = FontStyle.Bold | FontStyle.Italic;
            DrawFit(g, name, uiFamily, nameStyle, 58 * s, Color.White, nameRect, align);
            DrawFit(g, sub, uiFamily, nameStyle, 30 * s, Color.FromArgb(220, 240, 255), shortRect, align);
            float nameW = MeasureFitWidth(g, name, uiFamily, nameStyle, 58 * s, nameRect);
            float shortW = MeasureFitWidth(g, sub, uiFamily, nameStyle, 30 * s, shortRect);
            if (nameW > nameRect.Width) nameW = nameRect.Width;
            if (shortW > shortRect.Width) shortW = shortRect.Width;
            float textW = nameW > shortW ? nameW : shortW;
            float textLeft = home ? nameRect.X : nameRect.Right - textW;
            float textRight = textLeft + textW;
            if (home)
                DrawTeamColorBar(g, textLeft - barGap - barW, nameY, barW, blockH, teamColor, s);
            else
                DrawTeamColorBar(g, textRight + barGap, nameY, barW, blockH, teamColor, s);
        }

        void DrawTeamColorBar(Graphics g, float x, float y, float w, float h, Color color, float s)
        {
            RectangleF bar = new RectangleF(x, y, w, h);
            using (SolidBrush br = new SolidBrush(color))
                g.FillRectangle(br, bar);
            using (Pen pen = new Pen(Color.White, Math.Max(1.5f, 2f * s)))
                g.DrawRectangle(pen, bar.X, bar.Y, bar.Width, bar.Height);
        }

        float MeasureFitWidth(Graphics g, string text, FontFamily family, FontStyle style, float size, RectangleF rect)
        {
            if (string.IsNullOrEmpty(text) || size < 6f)
                return 0f;
            float use = size;
            Font font = null;
            try
            {
                for (int i = 0; i < 12; i++)
                {
                    if (font != null) font.Dispose();
                    font = CreateSafeFont(family, use, style);
                    SizeF m = g.MeasureString(text, font);
                    if (m.Width <= rect.Width && m.Height <= rect.Height + 6)
                        return m.Width;
                    use *= 0.9f;
                    if (use < 8f)
                        return m.Width;
                }
                return g.MeasureString(text, font).Width;
            }
            finally
            {
                if (font != null) font.Dispose();
            }
        }

        void DrawLogoBadge(Graphics g, bool home, float cx, float cy, float size)
        {
            Image logo = home ? homeLogo : awayLogo;
            RectangleF box = new RectangleF(cx - size / 2f, cy - size / 2f, size, size);
            if (logo != null)
            {
                Bitmap scaled = home
                    ? EnsureScaledLogo(logo, size, ref homeLogoScaled, ref homeLogoScaledSize)
                    : EnsureScaledLogo(logo, size, ref awayLogoScaled, ref awayLogoScaledSize);
                g.DrawImage(scaled, cx - scaled.Width / 2f, cy - scaled.Height / 2f, scaled.Width, scaled.Height);
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(box);
                Color fill = home ? state.HomeColor : state.AwayColor;
                using (SolidBrush br = new SolidBrush(Color.FromArgb(220, fill)))
                    g.FillEllipse(br, box);
                string shortName = home ? state.HomeShort : state.AwayShort;
                DrawFit(g, shortName.ToUpperInvariant(), uiFamily, FontStyle.Bold, size * 0.26f, Color.White, box, StringAlignment.Center);
                using (Pen pen = new Pen(Color.White, Math.Max(2f, size * 0.03f)))
                    g.DrawEllipse(pen, box);
            }
        }

        void DrawServeTriangle(Graphics g, float x, float y, float size, bool pointLeft, bool active)
        {
            PointF[] pts;
            if (pointLeft)
            {
                pts = new PointF[] {
                    new PointF(x, y),
                    new PointF(x + size, y - size * 0.58f),
                    new PointF(x + size, y + size * 0.58f)
                };
            }
            else
            {
                pts = new PointF[] {
                    new PointF(x, y),
                    new PointF(x - size, y - size * 0.58f),
                    new PointF(x - size, y + size * 0.58f)
                };
            }
            if (active)
            {
                using (SolidBrush br = new SolidBrush(Color.White))
                    g.FillPolygon(br, pts);
            }
            else
            {
                using (Pen pen = new Pen(AccentCyan, Math.Max(3f, size * 0.08f)))
                    g.DrawPolygon(pen, pts);
            }
        }

        void DrawSubCircles(Graphics g, bool home, float edgeX, float y, float size, float gap)
        {
            int used = home ? state.HomeSubs : state.AwaySubs;
            float total = 6 * size + 5 * gap;
            float x = home ? edgeX : edgeX - total;
            for (int i = 0; i < 6; i++)
            {
                RectangleF r = new RectangleF(x + i * (size + gap), y, size, size);
                if (i < used)
                {
                    using (SolidBrush br = new SolidBrush(AccentCyan))
                        g.FillEllipse(br, r);
                }
                using (Pen pen = new Pen(AccentCyan, Math.Max(2.5f, size * 0.12f)))
                    g.DrawEllipse(pen, r);
            }
            string label = "ЗАМЕНЫ";
            RectangleF text = home
                ? new RectangleF(x + total + 14, y - 6, 170, size + 12)
                : new RectangleF(x - 184, y - 6, 170, size + 12);
            DrawFit(g, label, uiFamily, FontStyle.Bold | FontStyle.Italic, size * 0.72f, Color.White, text,
                home ? StringAlignment.Near : StringAlignment.Far);
        }

        void DrawFoulRow(Graphics g, bool home, float edgeX, float y, float size, float gap)
        {
            int fouls = home ? state.HomeFouls : state.AwayFouls;
            int shown = 5;
            float total = shown * size + (shown - 1) * gap;
            float x = home ? edgeX : edgeX - total;
            for (int i = 0; i < shown; i++)
            {
                RectangleF r = new RectangleF(x + i * (size + gap), y, size, size);
                bool on = i < fouls;
                if (on)
                {
                    Color fill = fouls >= 5 ? AccentRed : AccentCyan;
                    using (SolidBrush br = new SolidBrush(fill))
                        g.FillEllipse(br, r);
                }
                using (Pen pen = new Pen(on && fouls >= 5 ? AccentRed : AccentCyan, Math.Max(2f, size * 0.12f)))
                    g.DrawEllipse(pen, r);
            }
            string label = "ФОЛЫ " + fouls.ToString();
            RectangleF text = home
                ? new RectangleF(x, y + size + 8, total + 40, 32)
                : new RectangleF(x - 40, y + size + 8, total + 40, 32);
            DrawFit(g, label, uiFamily, FontStyle.Bold, size * 0.5f, Color.White, text, StringAlignment.Center);
        }

        void DrawClockBox(Graphics g, int w, float sx, float sy, float s, float y)
        {
            string value;
            if (state.Sport == SportKind.Volleyball && state.ClockMs <= 0 && !state.ClockRunning)
                value = DateTime.Now.ToString("HH:mm");
            else
                value = state.FormatClock();
            DrawClockBoxText(g, w, sx, sy, s, y, "ЧАСЫ", value);
        }

        void DrawClockBoxText(Graphics g, int w, float sx, float sy, float s, float y, string caption, string value)
        {
            float boxW = 292 * sx;
            float boxH = 98 * sy;
            float x = (w - boxW) / 2f;
            RectangleF box = new RectangleF(x, y, boxW, boxH);
            using (GraphicsPath path = RoundRect(box, 18 * s))
            using (Pen pen = new Pen(Color.White, Math.Max(3f, 4.5f * s)))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(36, 8, 28, 110)))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
            DrawFit(g, caption, uiFamily, FontStyle.Bold | FontStyle.Italic, 18 * s, Color.White,
                new RectangleF(x, y - 26 * sy, boxW, 26 * sy), StringAlignment.Center);
            GraphicsState st = g.Save();
            g.SetClip(box);
            DrawClockCentered(g, value, 80 * s, box);
            g.Restore(st);
        }

        void DrawClockCentered(Graphics g, string text, float size, RectangleF box)
        {
            if (string.IsNullOrEmpty(text) || size < 6f)
                return;
            float use = size;
            for (int i = 0; i < 8; i++)
            {
                using (GraphicsPath path = new GraphicsPath())
                using (StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone())
                {
                    sf.FormatFlags = sf.FormatFlags | StringFormatFlags.NoWrap;
                    path.AddString(text, clockFamily, (int)FontStyle.Bold, use, Point.Empty, sf);
                    RectangleF bounds = path.GetBounds();
                    if (bounds.Width <= box.Width - 16f || use < 10f)
                    {
                        float dx = box.X + (box.Width - bounds.Width) / 2f - bounds.X;
                        float dy = box.Y + (box.Height - bounds.Height) / 2f - bounds.Y;
                        using (Matrix matrix = new Matrix())
                        {
                            matrix.Translate(dx, dy);
                            path.Transform(matrix);
                        }
                        using (SolidBrush br = new SolidBrush(Color.White))
                            g.FillPath(br, path);
                        return;
                    }
                }
                use *= 0.92f;
            }
        }

        void DrawSetColumn(Graphics g, bool home, float x, float y, float sx, float sy, float s)
        {
            int start = home ? 0 : 2;
            int end = home ? 2 : 4;
            float rowH = 64 * sy;
            float numW = 46 * sx;
            float rowW = 300 * sx;
            float barX = home ? x + numW : x;
            for (int i = start; i < end; i++)
            {
                float ry = y + (i - start) * (rowH + 18 * sy);
                RectangleF row = new RectangleF(barX, ry, rowW, rowH);
                using (SolidBrush br = new SolidBrush(Color.FromArgb(210, 8, 42, 132)))
                    g.FillRectangle(br, row);

                GraphicsState st = g.Save();
                g.SetClip(row);
                using (Pen stripe = new Pen(Color.FromArgb(150, 70, 170, 245), Math.Max(7f, 9 * sx)))
                {
                    for (float lx = row.X - row.Height; lx < row.Right + row.Height; lx += 24 * sx)
                        g.DrawLine(stripe, lx, row.Bottom, lx + row.Height, row.Y);
                }
                g.Restore(st);

                string num = (i + 1).ToString();
                float numX = home ? x : barX + rowW + 4 * sx;
                DrawFit(g, num, displayFamily, FontStyle.Bold, 34 * s, AccentIce,
                    new RectangleF(numX, ry, numW, rowH), StringAlignment.Center);

                RectangleF scoreRect = new RectangleF(barX + 12 * sx, ry, rowW - 24 * sx, rowH);
                int setNo = i + 1;
                if (setNo == state.Period && !state.MatchOver)
                {
                    if (!skipScoreDraw)
                        DrawLiveSetScore(g, scoreRect, 34 * s);
                }
                else
                    DrawFit(g, SetScoreText(i), displayFamily, FontStyle.Bold, 34 * s, Color.White, scoreRect, StringAlignment.Center);
            }
        }

        string SetScoreText(int index)
        {
            int setNo = index + 1;
            if (setNo < state.Period || (state.MatchOver && (state.HomeSetPoints[index] > 0 || state.AwaySetPoints[index] > 0)))
            {
                if (state.HomeSetPoints[index] == 0 && state.AwaySetPoints[index] == 0)
                    return "--:--";
                return state.HomeSetPoints[index].ToString() + ":" + state.AwaySetPoints[index].ToString();
            }
            if (setNo == state.Period && !state.MatchOver)
                return state.HomeScore.ToString() + ":" + state.AwayScore.ToString();
            return "--:--";
        }

        void DrawTournamentLogo(Graphics g, float cx, float cy, float size)
        {
            if (tournamentLogo == null)
                return;
            Bitmap scaled = EnsureScaledLogo(tournamentLogo, size, ref tournamentLogoScaled, ref tournamentLogoScaledSize);
            g.DrawImage(scaled, cx - scaled.Width / 2f, cy - scaled.Height / 2f, scaled.Width, scaled.Height);
        }

        static Bitmap EnsureScaledLogo(Image src, float size, ref Bitmap cache, ref float cacheSize)
        {
            int px = Math.Max(1, (int)Math.Round(size));
            if (cache != null && Math.Abs(cacheSize - px) < 0.5f)
                return cache;
            if (cache != null)
                cache.Dispose();
            float scale = Math.Min(px / (float)src.Width, px / (float)src.Height);
            int dw = Math.Max(1, (int)Math.Round(src.Width * scale));
            int dh = Math.Max(1, (int)Math.Round(src.Height * scale));
            cache = new Bitmap(dw, dh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            cacheSize = px;
            using (Graphics cg = Graphics.FromImage(cache))
            {
                cg.Clear(Color.Transparent);
                cg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                cg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                cg.DrawImage(src, 0, 0, dw, dh);
            }
            return cache;
        }

        static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        static RectangleF VolleyScoreRect(float sx, float sy)
        {
            return new RectangleF(380 * sx, 268 * sy, 1160 * sx, 286 * sy);
        }

        void DrawVolleyScore(Graphics g, RectangleF rect, float size)
        {
            if (skipScoreDraw)
                return;
            string score = homeTo.ToString() + ":" + awayTo.ToString();
            if (scoreAnimFrame >= 1f || (homeFrom == homeTo && awayFrom == awayTo))
            {
                DrawFit(g, score, displayFamily, FontStyle.Bold, size, Color.White, rect, StringAlignment.Center);
                return;
            }
            DrawAnimatedPair(g, rect, size);
        }

        void DrawLiveSetScore(Graphics g, RectangleF rect, float size)
        {
            string score = homeTo.ToString() + ":" + awayTo.ToString();
            if (scoreAnimFrame >= 1f || (homeFrom == homeTo && awayFrom == awayTo))
            {
                DrawFit(g, score, displayFamily, FontStyle.Bold, size, Color.White, rect, StringAlignment.Center);
                return;
            }
            DrawAnimatedPair(g, rect, size);
        }

        ScoreAnimPlan PreparePair(Graphics g, RectangleF rect, float size)
        {
            ScoreAnimPlan plan = new ScoreAnimPlan();
            string fromScore = homeFrom.ToString() + ":" + awayFrom.ToString();
            string toScore = homeTo.ToString() + ":" + awayTo.ToString();
            string layout = fromScore.Length == toScore.Length ? fromScore : toScore;
            string fitText = fromScore.Length >= toScore.Length ? fromScore : toScore;
            float use = FitSize(g, fitText, displayFamily, FontStyle.Bold, size, rect);
            Font font = CreateSafeFont(displayFamily, use, FontStyle.Bold);
            try
            {
                RectangleF[] boxes = MeasureChars(g, layout, font, rect);
                int colonAt = layout.IndexOf(':');
                RectangleF colonBox = boxes[colonAt];
                bool[] change = new bool[layout.Length];
                string[] rollFrom = new string[layout.Length];
                string[] rollTo = new string[layout.Length];
                MarkSideRoll(change, rollFrom, rollTo, layout, boxes, 0, colonAt, homeFrom.ToString(), homeTo.ToString());
                MarkSideRoll(change, rollFrom, rollTo, layout, boxes, colonAt + 1, layout.Length - colonAt - 1, awayFrom.ToString(), awayTo.ToString());

                Rectangle dest = Rectangle.Round(rect);
                dest.Inflate(2, 2);
                plan.StaticDest = dest;
                plan.StaticLayer = new Bitmap(Math.Max(1, dest.Width), Math.Max(1, dest.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                int rollCount = 0;
                for (int i = 0; i < layout.Length; i++)
                    if (change[i] && rollFrom[i] != null)
                        rollCount++;
                plan.Rolls = new RollSprite[rollCount];
                int rollAt = 0;
                using (Graphics sg = Graphics.FromImage(plan.StaticLayer))
                {
                    sg.Clear(Color.Transparent);
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    sg.TextRenderingHint = TextRenderingHint.AntiAlias;
                    sg.TranslateTransform(-dest.X, -dest.Y);
                    Region clip = new Region(rect);
                    RectangleF[] rolls = new RectangleF[layout.Length];
                    for (int i = 0; i < layout.Length; i++)
                    {
                        if (!change[i] || rollFrom[i] == null)
                            continue;
                        bool homeSide = i < colonAt;
                        float limit = homeSide ? colonBox.Left - 3f : colonBox.Right + 3f;
                        RectangleF strip = DigitStrip(g, font, rect, boxes[i], rollFrom[i], rollTo[i], limit, homeSide);
                        if (rollFrom[i].Length == 1)
                            strip = ClampStrip(strip, boxes, i, rect);
                        rolls[i] = RollBand(rect, boxes[i], strip, font.Size);
                        clip.Exclude(strip);
                    }
                    GraphicsState st = sg.Save();
                    sg.Clip = clip;
                    DrawExact(sg, layout, font, rect, StringAlignment.Center);
                    sg.Restore(st);
                    clip.Dispose();

                    for (int i = 0; i < layout.Length; i++)
                    {
                        if (!change[i] || rollFrom[i] == null)
                            continue;
                        plan.Rolls[rollAt++] = MakeRoll(g, font, rect, boxes[i], rolls[i], rollFrom[i], rollTo[i]);
                    }
                }
            }
            finally
            {
                font.Dispose();
            }
            return plan;
        }

        RollSprite MakeRoll(Graphics g, Font font, RectangleF scoreRect, RectangleF target, RectangleF band, string fromText, string toText)
        {
            RollSprite roll = new RollSprite();
            roll.Band = Rectangle.Round(band);
            roll.Travel = Math.Max(band.Height * 1.02f, 16f);
            roll.Dir = 1f;
            try
            {
                if (int.Parse(toText) < int.Parse(fromText))
                    roll.Dir = -1f;
            }
            catch { }
            roll.From = RenderDigit(g, font, scoreRect, target, roll.Band, fromText);
            roll.To = RenderDigit(g, font, scoreRect, target, roll.Band, toText);
            return roll;
        }

        Bitmap RenderDigit(Graphics measure, Font font, RectangleF scoreRect, RectangleF target, Rectangle band, string text)
        {
            Bitmap bmp = new Bitmap(Math.Max(1, band.Width), Math.Max(1, band.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.Clear(Color.Transparent);
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.TextRenderingHint = TextRenderingHint.AntiAlias;
                bg.TranslateTransform(-band.X, -band.Y);
                DrawAlignedDigit(measure, font, scoreRect, target, text, bg);
            }
            return bmp;
        }

        static void DrawAlignedDigit(Graphics measure, Font font, RectangleF scoreRect, RectangleF target, string text, Graphics dest)
        {
            SizeF m = measure.MeasureString(text, font);
            float width = Math.Max(m.Width, target.Width) + 8f;
            RectangleF trial = new RectangleF(target.X + target.Width / 2f - width / 2f, scoreRect.Y, width, scoreRect.Height);
            float wantX = target.X + target.Width / 2f;
            for (int i = 0; i < 2; i++)
            {
                RectangleF got = MeasureRange(measure, text, font, trial, 0, text.Length);
                trial.X += wantX - (got.X + got.Width / 2f);
            }
            DrawExact(dest, text, font, trial, StringAlignment.Center);
        }

        sealed class ScoreAnimPlan : IDisposable
        {
            public Bitmap StaticLayer;
            public Rectangle StaticDest;
            public RollSprite[] Rolls = new RollSprite[0];

            public void Dispose()
            {
                if (StaticLayer != null) { StaticLayer.Dispose(); StaticLayer = null; }
                if (Rolls != null)
                {
                    for (int i = 0; i < Rolls.Length; i++)
                        if (Rolls[i] != null) Rolls[i].Dispose();
                }
            }
        }

        sealed class RollSprite : IDisposable
        {
            public Bitmap From;
            public Bitmap To;
            public Rectangle Band;
            public float Travel;
            public float Dir;

            public void Dispose()
            {
                if (From != null) { From.Dispose(); From = null; }
                if (To != null) { To.Dispose(); To = null; }
            }
        }

        void DrawAnimatedPair(Graphics g, RectangleF rect, float size)
        {
            string fromScore = homeFrom.ToString() + ":" + awayFrom.ToString();
            string toScore = homeTo.ToString() + ":" + awayTo.ToString();
            string layout = fromScore.Length == toScore.Length ? fromScore : toScore;
            string fitText = fromScore.Length >= toScore.Length ? fromScore : toScore;
            float use = FitSize(g, fitText, displayFamily, FontStyle.Bold, size, rect);
            Font font = CreateSafeFont(displayFamily, use, FontStyle.Bold);
            try
            {
                RectangleF[] boxes = MeasureChars(g, layout, font, rect);
                int colonAt = layout.IndexOf(':');
                RectangleF colonBox = boxes[colonAt];
                bool[] change = new bool[layout.Length];
                string[] rollFrom = new string[layout.Length];
                string[] rollTo = new string[layout.Length];
                MarkSideRoll(change, rollFrom, rollTo, layout, boxes, 0, colonAt, homeFrom.ToString(), homeTo.ToString());
                MarkSideRoll(change, rollFrom, rollTo, layout, boxes, colonAt + 1, layout.Length - colonAt - 1, awayFrom.ToString(), awayTo.ToString());

                RectangleF[] strips = new RectangleF[layout.Length];
                RectangleF[] rolls = new RectangleF[layout.Length];
                Region clip = new Region(rect);
                for (int i = 0; i < layout.Length; i++)
                {
                    if (!change[i])
                        continue;
                    bool homeSide = i < colonAt;
                    float limit = homeSide ? colonBox.Left - 3f : colonBox.Right + 3f;
                    strips[i] = DigitStrip(g, font, rect, boxes[i], rollFrom[i], rollTo[i], limit, homeSide);
                    if (rollFrom[i].Length == 1)
                        strips[i] = ClampStrip(strips[i], boxes, i, rect);
                    rolls[i] = RollBand(rect, boxes[i], strips[i], font.Size);
                    clip.Exclude(strips[i]);
                }
                GraphicsState st = g.Save();
                g.Clip = clip;
                DrawExact(g, layout, font, rect, StringAlignment.Center);
                g.Restore(st);
                clip.Dispose();

                for (int i = 0; i < layout.Length; i++)
                {
                    if (!change[i] || rollFrom[i] == null)
                        continue;
                    DrawRollingAligned(g, rollFrom[i], rollTo[i], scoreAnimFrame, font, rect, boxes[i], rolls[i]);
                }
            }
            finally
            {
                font.Dispose();
            }
        }

        static void MarkSideRoll(bool[] change, string[] rollFrom, string[] rollTo, string layout, RectangleF[] boxes, int start, int count, string fromText, string toText)
        {
            if (fromText == toText)
                return;
            if (fromText.Length == toText.Length && count == fromText.Length)
            {
                for (int i = 0; i < count; i++)
                {
                    if (fromText[i] == toText[i])
                        continue;
                    change[start + i] = true;
                    rollFrom[start + i] = fromText[i].ToString();
                    rollTo[start + i] = toText[i].ToString();
                }
                return;
            }
            RectangleF union = boxes[start];
            for (int i = 1; i < count; i++)
                union = RectangleF.Union(union, boxes[start + i]);
            boxes[start] = union;
            change[start] = true;
            rollFrom[start] = fromText;
            rollTo[start] = toText;
        }

        static RectangleF[] MeasureChars(Graphics g, string text, Font font, RectangleF rect)
        {
            RectangleF[] boxes = new RectangleF[text.Length];
            using (StringFormat sf = ScoreFormat(StringAlignment.Center))
            {
                CharacterRange[] ranges = new CharacterRange[text.Length];
                for (int i = 0; i < text.Length; i++)
                    ranges[i] = new CharacterRange(i, 1);
                sf.SetMeasurableCharacterRanges(ranges);
                Region[] parts = g.MeasureCharacterRanges(text, font, rect, sf);
                try
                {
                    for (int i = 0; i < parts.Length; i++)
                        boxes[i] = parts[i].GetBounds(g);
                }
                finally
                {
                    for (int i = 0; i < parts.Length; i++)
                        parts[i].Dispose();
                }
            }
            return boxes;
        }

        static RectangleF ClampStrip(RectangleF strip, RectangleF[] boxes, int index, RectangleF scoreRect)
        {
            float left = strip.Left;
            float right = strip.Right;
            if (index > 0)
            {
                float mid = (boxes[index - 1].Right + boxes[index].Left) / 2f;
                if (left < mid) left = mid;
            }
            if (index + 1 < boxes.Length)
            {
                float mid = (boxes[index].Right + boxes[index + 1].Left) / 2f;
                if (right > mid) right = mid;
            }
            if (left < scoreRect.X) left = scoreRect.X;
            if (right > scoreRect.Right) right = scoreRect.Right;
            if (right - left < 6f)
                return strip;
            return new RectangleF(left, strip.Y, right - left, strip.Height);
        }

        static RectangleF RollBand(RectangleF scoreRect, RectangleF glyph, RectangleF strip, float fontSize)
        {
            float glyphH = glyph.Height;
            if (glyphH < fontSize * 0.45f || glyphH > scoreRect.Height)
                glyphH = Math.Min(scoreRect.Height, fontSize * 1.05f);
            float pad = Math.Max(8f, fontSize * 0.22f);
            float top = glyph.Y - pad;
            float bottom = glyph.Y + glyphH + pad;
            if (top < scoreRect.Y) top = scoreRect.Y;
            if (bottom > scoreRect.Bottom) bottom = scoreRect.Bottom;
            if (bottom - top < 8f)
            {
                top = scoreRect.Y;
                bottom = scoreRect.Bottom;
            }
            return new RectangleF(strip.X, top, strip.Width, bottom - top);
        }

        RectangleF DigitStrip(Graphics g, Font font, RectangleF scoreRect, RectangleF glyph, string fromText, string toText, float limit, bool homeSide)
        {
            float need = Math.Max(glyph.Width, Math.Max(g.MeasureString(fromText, font).Width, g.MeasureString(toText, font).Width)) + 10f;
            float cx = glyph.X + glyph.Width / 2f;
            float x = cx - need / 2f;
            float right = x + need;
            if (homeSide && right > limit)
            {
                right = limit;
                x = right - need;
            }
            if (!homeSide && x < limit)
            {
                x = limit;
                right = x + need;
            }
            if (x < scoreRect.X) x = scoreRect.X;
            if (right > scoreRect.Right) right = scoreRect.Right;
            return new RectangleF(x, scoreRect.Y, Math.Max(8f, right - x), scoreRect.Height);
        }

        static RectangleF MeasureRange(Graphics g, string text, Font font, RectangleF rect, int first, int length)
        {
            using (StringFormat sf = ScoreFormat(StringAlignment.Center))
            {
                sf.SetMeasurableCharacterRanges(new CharacterRange[] { new CharacterRange(first, length) });
                Region[] parts = g.MeasureCharacterRanges(text, font, rect, sf);
                try
                {
                    return parts[0].GetBounds(g);
                }
                finally
                {
                    parts[0].Dispose();
                }
            }
        }

        static StringFormat ScoreFormat(StringAlignment align)
        {
            StringFormat sf = new StringFormat();
            sf.Alignment = align;
            sf.LineAlignment = StringAlignment.Center;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            sf.Trimming = StringTrimming.EllipsisCharacter;
            return sf;
        }

        static void DrawExact(Graphics g, string text, Font font, RectangleF rect, StringAlignment align)
        {
            using (StringFormat sf = ScoreFormat(align))
            using (SolidBrush br = new SolidBrush(Color.White))
                g.DrawString(text, font, br, rect, sf);
        }

        void DrawRollingAligned(Graphics g, string fromText, string toText, float t, Font font, RectangleF scoreRect, RectangleF target, RectangleF strip)
        {
            float dir = 1f;
            try
            {
                if (int.Parse(toText) < int.Parse(fromText))
                    dir = -1f;
            }
            catch { }
            float ease = EaseOut(t);
            float travel = Math.Max(strip.Height * 1.02f, 16f);
            int bx = (int)Math.Floor(strip.X);
            int by = (int)Math.Floor(strip.Y);
            int bw = Math.Max(1, (int)Math.Ceiling(strip.Right) - bx);
            int bh = Math.Max(1, (int)Math.Ceiling(strip.Bottom) - by);
            using (Bitmap layer = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (Graphics bg = Graphics.FromImage(layer))
            {
                bg.Clear(Color.Transparent);
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.TextRenderingHint = TextRenderingHint.AntiAlias;
                bg.TranslateTransform(-bx, -by);
                DrawAlignedDigit(bg, fromText, font, scoreRect, target, -dir * ease * travel);
                DrawAlignedDigit(bg, toText, font, scoreRect, target, dir * (1f - ease) * travel);
                g.DrawImage(layer, bx, by, bw, bh);
            }
        }

        static void DrawAlignedDigit(Graphics g, string text, Font font, RectangleF scoreRect, RectangleF target, float yShift)
        {
            SizeF m = g.MeasureString(text, font);
            float width = Math.Max(m.Width, target.Width) + 8f;
            RectangleF trial = new RectangleF(target.X + target.Width / 2f - width / 2f, scoreRect.Y, width, scoreRect.Height);
            float wantX = target.X + target.Width / 2f;
            for (int i = 0; i < 2; i++)
            {
                RectangleF got = MeasureRange(g, text, font, trial, 0, text.Length);
                trial.X += wantX - (got.X + got.Width / 2f);
            }
            GraphicsState st = g.Save();
            g.TranslateTransform(0f, yShift);
            DrawExact(g, text, font, trial, StringAlignment.Center);
            g.Restore(st);
        }

        void DrawSideScore(Graphics g, bool home, RectangleF rect, float size)
        {
            if (skipScoreDraw)
                return;
            int from = home ? homeFrom : awayFrom;
            int to = home ? homeTo : awayTo;
            DrawRollingNumber(g, from, to, scoreAnimFrame, size, rect);
        }

        void DrawRollingNumber(Graphics g, int from, int to, float t, float size, RectangleF rect)
        {
            string fromText = from.ToString();
            string toText = to.ToString();
            if (t >= 1f || from == to)
            {
                DrawFit(g, toText, displayFamily, FontStyle.Bold, size, Color.White, rect, StringAlignment.Center);
                return;
            }

            float dir = to >= from ? 1f : -1f;
            float ease = EaseOut(t);
            float travel = Math.Min(rect.Height, Math.Max(size * 1.15f, 28f));
            int bx = (int)Math.Floor(rect.X);
            int by = (int)Math.Floor(rect.Y);
            int bw = Math.Max(1, (int)Math.Ceiling(rect.Right) - bx);
            int bh = Math.Max(1, (int)Math.Ceiling(rect.Bottom) - by);
            using (Bitmap layer = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (Graphics bg = Graphics.FromImage(layer))
            {
                bg.Clear(Color.Transparent);
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.TextRenderingHint = TextRenderingHint.AntiAlias;
                bg.TranslateTransform(-bx, -by);
                RectangleF oldRect = rect;
                RectangleF newRect = rect;
                oldRect.Y -= dir * ease * travel;
                newRect.Y += dir * (1f - ease) * travel;
                DrawFit(bg, fromText, displayFamily, FontStyle.Bold, size, Color.White, oldRect, StringAlignment.Center);
                DrawFit(bg, toText, displayFamily, FontStyle.Bold, size, Color.White, newRect, StringAlignment.Center);
                g.DrawImage(layer, bx, by, bw, bh);
            }
        }

        float FitSize(Graphics g, string text, FontFamily family, FontStyle style, float size, RectangleF rect)
        {
            float use = size;
            Font font = null;
            try
            {
                for (int i = 0; i < 12; i++)
                {
                    if (font != null) font.Dispose();
                    font = CreateSafeFont(family, use, style);
                    SizeF m = g.MeasureString(text, font);
                    if (m.Width <= rect.Width && m.Height <= rect.Height + 6)
                        break;
                    use *= 0.9f;
                    if (use < 8f)
                        break;
                }
                return use;
            }
            finally
            {
                if (font != null) font.Dispose();
            }
        }

        void DrawFit(Graphics g, string text, FontFamily family, FontStyle style, float size, Color color, RectangleF rect, StringAlignment align)
        {
            if (string.IsNullOrEmpty(text) || size < 6f)
                return;
            float use = size;
            Font font = null;
            try
            {
                for (int i = 0; i < 12; i++)
                {
                    if (font != null) font.Dispose();
                    font = CreateSafeFont(family, use, style);
                    SizeF m = g.MeasureString(text, font);
                    if (m.Width <= rect.Width && m.Height <= rect.Height + 6)
                        break;
                    use *= 0.9f;
                    if (use < 8f)
                        break;
                }
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = align;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    using (SolidBrush br = new SolidBrush(color))
                        g.DrawString(text, font, br, rect, sf);
                }
            }
            finally
            {
                if (font != null) font.Dispose();
            }
        }

        static Font CreateSafeFont(FontFamily family, float size, FontStyle style)
        {
            try
            {
                if (family.IsStyleAvailable(style))
                    return new Font(family, size, style, GraphicsUnit.Pixel);
            }
            catch { }
            FontStyle fallback = (style & FontStyle.Italic) == FontStyle.Italic ? FontStyle.Italic : FontStyle.Regular;
            try
            {
                if (family.IsStyleAvailable(FontStyle.Bold))
                    return new Font(family, size, FontStyle.Bold, GraphicsUnit.Pixel);
            }
            catch { }
            try
            {
                return new Font(family, size, fallback, GraphicsUnit.Pixel);
            }
            catch
            {
                return new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);
            }
        }

        void EnsureBackground()
        {
            string path = state.ResolveBackgroundPath();
            if (backgroundLoaded != path)
            {
                if (background != null) { background.Dispose(); background = null; }
                background = LoadLogo(path);
                backgroundLoaded = path == null ? "" : path;
                if (backgroundFrame != null) { backgroundFrame.Dispose(); backgroundFrame = null; }
                backgroundFrameKey = null;
                DropAnimBase();
            }
        }

        void EnsureTournamentLogo()
        {
            string path = state.TournamentLogoPath == null ? "" : state.TournamentLogoPath;
            if (tournamentLogoLoaded != path)
            {
                if (tournamentLogo != null) { tournamentLogo.Dispose(); tournamentLogo = null; }
                tournamentLogo = LoadLogo(path);
                tournamentLogoLoaded = path;
                if (tournamentLogoScaled != null) { tournamentLogoScaled.Dispose(); tournamentLogoScaled = null; }
                tournamentLogoScaledSize = 0;
            }
        }

        void EnsureLogos()
        {
            if (homeLogoLoaded != state.HomeLogoPath)
            {
                if (homeLogo != null) { homeLogo.Dispose(); homeLogo = null; }
                homeLogo = LoadLogo(state.HomeLogoPath);
                homeLogoLoaded = state.HomeLogoPath == null ? "" : state.HomeLogoPath;
                if (homeLogoScaled != null) { homeLogoScaled.Dispose(); homeLogoScaled = null; }
                homeLogoScaledSize = 0;
            }
            if (awayLogoLoaded != state.AwayLogoPath)
            {
                if (awayLogo != null) { awayLogo.Dispose(); awayLogo = null; }
                awayLogo = LoadLogo(state.AwayLogoPath);
                awayLogoLoaded = state.AwayLogoPath == null ? "" : state.AwayLogoPath;
                if (awayLogoScaled != null) { awayLogoScaled.Dispose(); awayLogoScaled = null; }
                awayLogoScaledSize = 0;
            }
        }

        static Image LoadLogo(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    return null;
                using (Image tmp = Image.FromFile(path))
                    return new Bitmap(tmp);
            }
            catch
            {
                return null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (scoreAnimTimer != null)
                {
                    scoreAnimTimer.Stop();
                    scoreAnimTimer.Dispose();
                }
                if (homeLogo != null) homeLogo.Dispose();
                if (awayLogo != null) awayLogo.Dispose();
                if (background != null) background.Dispose();
                if (tournamentLogo != null) tournamentLogo.Dispose();
                if (backgroundFrame != null) backgroundFrame.Dispose();
                if (homeLogoScaled != null) homeLogoScaled.Dispose();
                if (awayLogoScaled != null) awayLogoScaled.Dispose();
                if (tournamentLogoScaled != null) tournamentLogoScaled.Dispose();
                DropAnimBase();
            }
            base.Dispose(disposing);
        }
    }
}
