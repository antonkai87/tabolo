using System;
using System.Drawing;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class ScoreboardForm : Form
    {
        readonly Control board;
        public bool AllowClose;

        public ScoreboardForm(MatchState state)
            : this(new ScoreboardControl(state))
        {
        }

        public ScoreboardForm(Control board)
        {
            this.board = board;
            board.Dock = DockStyle.Fill;
            Controls.Add(board);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            KeyPreview = true;
            DoubleBuffered = true;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;
                cp.ExStyle |= 0x00000080;
                return cp;
            }
        }

        public void PlaceOnScreen(Screen screen, bool fullscreen)
        {
            if (screen == null)
                screen = Screen.PrimaryScreen;
            if (fullscreen)
            {
                WindowState = FormWindowState.Normal;
                Bounds = screen.Bounds;
            }
            else
            {
                Rectangle wa = screen.WorkingArea;
                int w = Math.Min(1280, wa.Width - 40);
                int h = Math.Min(720, wa.Height - 40);
                WindowState = FormWindowState.Normal;
                Bounds = new Rectangle(wa.X + (wa.Width - w) / 2, wa.Y + (wa.Height - h) / 2, w, h);
            }
        }

        public bool AnimationActive
        {
            get
            {
                ScoreboardControl scoreboard = board as ScoreboardControl;
                return scoreboard != null && scoreboard.ScoreAnimationActive;
            }
        }

        public void RefreshBoard()
        {
            board.Invalidate();
        }

        public void PaintBoard()
        {
            board.Invalidate();
            board.Update();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
