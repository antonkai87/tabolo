using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class RosterBoardControl : Control
    {
        readonly MatchState state;
        Image homeLogo;
        Image awayLogo;
        Image background;
        string homeLogoLoaded;
        string awayLogoLoaded;
        string backgroundLoaded;
        Bitmap backgroundFrame;
        string backgroundFrameKey;
        Bitmap homeLogoScaled;
        Bitmap awayLogoScaled;
        float homeLogoScaledSize;
        float awayLogoScaledSize;
        readonly FontFamily displayFamily;
        readonly FontFamily uiFamily;

        static readonly Color BoardBlue = Color.FromArgb(16, 58, 196);
        static readonly Color BoardDeep = Color.FromArgb(10, 36, 140);

        public RosterBoardControl(MatchState state)
        {
            this.state = state;
            displayFamily = FindFamily(new string[] { "Arial Black", "Segoe UI Black", "Arial" });
            uiFamily = FindFamily(new string[] { "Arial Black", "Segoe UI Black", "Arial" });
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = BoardBlue;
            homeLogoLoaded = "";
            awayLogoLoaded = "";
            backgroundLoaded = "";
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

            EnsureImages();
            DrawBackground(g, w, h);

            string title = state.Tournament == null ? "" : state.Tournament.Trim();
            if (title.Length > 0)
                DrawFit(g, title.ToUpperInvariant(), uiFamily, 34 * s, Color.White,
                    new RectangleF(360 * sx, 22 * sy, 1200 * sx, 46 * sy), StringAlignment.Center);
            DrawFit(g, "СОСТАВЫ", uiFamily, 26 * s, Color.FromArgb(180, 220, 255),
                new RectangleF(360 * sx, 68 * sy, 1200 * sx, 34 * sy), StringAlignment.Center);

            using (Pen split = new Pen(Color.FromArgb(160, 180, 220, 255), Math.Max(2f, 3f * s)))
                g.DrawLine(split, w / 2f, 150 * sy, w / 2f, h - 40 * sy);

            DrawTeam(g, true, 48 * sx, 150 * sy, w / 2f - 86 * sx, h - 190 * sy, sx, sy, s);
            DrawTeam(g, false, w / 2f + 38 * sx, 150 * sy, w / 2f - 86 * sx, h - 190 * sy, sx, sy, s);
        }

        void DrawTeam(Graphics g, bool home, float x, float y, float width, float height, float sx, float sy, float s)
        {
            Image logo = home ? homeLogo : awayLogo;
            string name = (home ? state.HomeName : state.AwayName).ToUpperInvariant();
            Color accent = home ? state.HomeColor : state.AwayColor;
            float logoSize = 78 * s;
            RectangleF logoBox = new RectangleF(x, y, logoSize, logoSize);
            if (logo != null)
            {
                Bitmap scaled = home
                    ? EnsureScaledLogo(logo, logoSize, ref homeLogoScaled, ref homeLogoScaledSize)
                    : EnsureScaledLogo(logo, logoSize, ref awayLogoScaled, ref awayLogoScaledSize);
                g.DrawImage(scaled, logoBox.X + (logoSize - scaled.Width) / 2f, logoBox.Y + (logoSize - scaled.Height) / 2f, scaled.Width, scaled.Height);
            }
            else
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(220, accent)))
                    g.FillEllipse(br, logoBox);
                DrawFit(g, (home ? state.HomeShort : state.AwayShort).ToUpperInvariant(), uiFamily, logoSize * 0.24f, Color.White, logoBox, StringAlignment.Center);
            }

            DrawFit(g, name, uiFamily, 40 * s, Color.White,
                new RectangleF(x + logoSize + 22 * sx, y + 10 * sy, width - logoSize - 28 * sx, 58 * sy), StringAlignment.Near);

            string[] numbers = home ? state.HomeNumbers : state.AwayNumbers;
            string[] players = home ? state.HomePlayers : state.AwayPlayers;
            int shown = 0;
            for (int i = 0; i < MatchState.MaxPlayers; i++)
            {
                if (HasPlayer(numbers, players, i))
                    shown++;
            }

            float listTop = y + logoSize + 24 * sy;
            float listH = height - logoSize - 24 * sy;
            if (shown == 0)
            {
                DrawFit(g, "Нет игроков", uiFamily, 28 * s, Color.FromArgb(210, 230, 255),
                    new RectangleF(x, listTop + 40 * sy, width, 40 * sy), StringAlignment.Center);
                return;
            }

            float rowH = Math.Min(58 * sy, listH / shown);
            float font = Math.Min(30 * s, rowH * 0.62f);
            int row = 0;
            for (int i = 0; i < MatchState.MaxPlayers; i++)
            {
                if (!HasPlayer(numbers, players, i))
                    continue;
                float ry = listTop + row * rowH;
                RectangleF bar = new RectangleF(x, ry, width, rowH - 8 * sy);
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(150, 8, 28, 90)))
                    g.FillRectangle(fill, bar);
                using (SolidBrush mark = new SolidBrush(accent))
                    g.FillRectangle(mark, bar.X, bar.Y, 8 * sx, bar.Height);

                string num = numbers != null && i < numbers.Length ? numbers[i] : "";
                string player = players != null && i < players.Length ? players[i] : "";
                if (string.IsNullOrEmpty(num)) num = (row + 1).ToString();
                DrawFit(g, num, displayFamily, font, Color.White,
                    new RectangleF(bar.X + 18 * sx, bar.Y, 78 * sx, bar.Height), StringAlignment.Center);
                DrawFit(g, player.ToUpperInvariant(), uiFamily, font, Color.White,
                    new RectangleF(bar.X + 104 * sx, bar.Y, bar.Width - 120 * sx, bar.Height), StringAlignment.Near);
                row++;
            }
        }

        static bool HasPlayer(string[] numbers, string[] players, int i)
        {
            string num = numbers != null && i < numbers.Length ? numbers[i] : "";
            string name = players != null && i < players.Length ? players[i] : "";
            return !string.IsNullOrEmpty(num) || !string.IsNullOrEmpty(name);
        }

        void DrawBackground(Graphics g, int w, int h)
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
                using (SolidBrush dim = new SolidBrush(Color.FromArgb(70, 2, 12, 36)))
                    g.FillRectangle(dim, 0, 0, w, h);
            }
            else
            {
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(22, 78, 214), BoardDeep, 90f))
                    g.FillRectangle(br, 0, 0, w, h);
            }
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

        void DrawFit(Graphics g, string text, FontFamily family, float size, Color color, RectangleF rect, StringAlignment align)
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
                    font = CreateSafeFont(family, use);
                    SizeF m = g.MeasureString(text, font);
                    if (m.Width <= rect.Width && m.Height <= rect.Height + 6)
                        break;
                    use *= 0.9f;
                    if (use < 8f)
                        break;
                }
                using (StringFormat sf = new StringFormat())
                using (SolidBrush br = new SolidBrush(color))
                {
                    sf.Alignment = align;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(text, font, br, rect, sf);
                }
            }
            finally
            {
                if (font != null) font.Dispose();
            }
        }

        static Font CreateSafeFont(FontFamily family, float size)
        {
            try
            {
                if (family.IsStyleAvailable(FontStyle.Bold))
                    return new Font(family, size, FontStyle.Bold, GraphicsUnit.Pixel);
            }
            catch { }
            return new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        void EnsureImages()
        {
            string path = state.ResolveBackgroundPath();
            if (backgroundLoaded != path)
            {
                if (background != null) { background.Dispose(); background = null; }
                background = LoadImage(path);
                backgroundLoaded = path == null ? "" : path;
                if (backgroundFrame != null) { backgroundFrame.Dispose(); backgroundFrame = null; }
                backgroundFrameKey = null;
            }
            if (homeLogoLoaded != state.HomeLogoPath)
            {
                if (homeLogo != null) { homeLogo.Dispose(); homeLogo = null; }
                homeLogo = LoadImage(state.HomeLogoPath);
                homeLogoLoaded = state.HomeLogoPath == null ? "" : state.HomeLogoPath;
                if (homeLogoScaled != null) { homeLogoScaled.Dispose(); homeLogoScaled = null; }
                homeLogoScaledSize = 0;
            }
            if (awayLogoLoaded != state.AwayLogoPath)
            {
                if (awayLogo != null) { awayLogo.Dispose(); awayLogo = null; }
                awayLogo = LoadImage(state.AwayLogoPath);
                awayLogoLoaded = state.AwayLogoPath == null ? "" : state.AwayLogoPath;
                if (awayLogoScaled != null) { awayLogoScaled.Dispose(); awayLogoScaled = null; }
                awayLogoScaledSize = 0;
            }
        }

        static Image LoadImage(string path)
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
                if (homeLogo != null) homeLogo.Dispose();
                if (awayLogo != null) awayLogo.Dispose();
                if (background != null) background.Dispose();
                if (backgroundFrame != null) backgroundFrame.Dispose();
                if (homeLogoScaled != null) homeLogoScaled.Dispose();
                if (awayLogoScaled != null) awayLogoScaled.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
