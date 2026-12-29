using System;
using System.Drawing;
using System.Windows.Forms;

namespace SportTabolo
{
    public sealed class PlayersForm : Form
    {
        readonly MatchState state;
        readonly TextBox[] homeNumbers;
        readonly TextBox[] homeNames;
        readonly TextBox[] awayNumbers;
        readonly TextBox[] awayNames;

        static readonly Color Bg = Color.FromArgb(16, 19, 26);
        static readonly Color CardAlt = Color.FromArgb(36, 43, 58);
        static readonly Color TextMain = Color.FromArgb(236, 239, 245);
        static readonly Color TextDim = Color.FromArgb(156, 166, 184);
        static readonly Color Accent = Color.FromArgb(232, 184, 74);
        static readonly Color Good = Color.FromArgb(46, 160, 98);

        public PlayersForm(MatchState state)
        {
            this.state = state;
            homeNumbers = new TextBox[MatchState.MaxPlayers];
            homeNames = new TextBox[MatchState.MaxPlayers];
            awayNumbers = new TextBox[MatchState.MaxPlayers];
            awayNames = new TextBox[MatchState.MaxPlayers];

            Text = "Список игроков";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(860, 680);
            MinimumSize = new Size(760, 640);
            BackColor = Bg;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 10f);
            BuildUi();
            LoadPlayers();
        }

        void BuildUi()
        {
            Label title = new Label();
            title.Text = "СОСТАВЫ КОМАНД";
            title.ForeColor = Accent;
            title.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            title.Location = new Point(16, 12);
            title.AutoSize = true;
            Controls.Add(title);

            BuildTeam(true, 16, state.HomeName);
            BuildTeam(false, 436, state.AwayName);

            Button ok = new Button();
            ok.Text = "Сохранить";
            ok.Location = new Point(560, 590);
            ok.Size = new Size(130, 36);
            ok.FlatStyle = FlatStyle.Flat;
            ok.FlatAppearance.BorderSize = 0;
            ok.BackColor = Good;
            ok.ForeColor = TextMain;
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            ok.Click += delegate { SavePlayers(); DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Отмена";
            cancel.Location = new Point(700, 590);
            cancel.Size = new Size(120, 36);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.FlatAppearance.BorderSize = 0;
            cancel.BackColor = CardAlt;
            cancel.ForeColor = TextMain;
            cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            cancel.Click += delegate { Close(); };
            Controls.Add(cancel);
        }

        void BuildTeam(bool home, int x, string teamName)
        {
            Label team = new Label();
            team.Text = teamName;
            team.ForeColor = TextMain;
            team.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            team.Location = new Point(x, 52);
            team.Size = new Size(390, 26);
            Controls.Add(team);

            Label numCap = Caption("№", x, 84);
            Label nameCap = Caption("Игрок", x + 64, 84);
            Controls.Add(numCap);
            Controls.Add(nameCap);

            for (int i = 0; i < MatchState.MaxPlayers; i++)
            {
                int y = 108 + i * 28;
                TextBox num = MakeBox(x, y, 54);
                TextBox name = MakeBox(x + 64, y, 326);
                if (home)
                {
                    homeNumbers[i] = num;
                    homeNames[i] = name;
                }
                else
                {
                    awayNumbers[i] = num;
                    awayNames[i] = name;
                }
                Controls.Add(num);
                Controls.Add(name);
            }
        }

        Label Caption(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = TextDim;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            return l;
        }

        TextBox MakeBox(int x, int y, int w)
        {
            TextBox t = new TextBox();
            t.Location = new Point(x, y);
            t.Size = new Size(w, 24);
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = CardAlt;
            t.ForeColor = TextMain;
            return t;
        }

        void LoadPlayers()
        {
            for (int i = 0; i < MatchState.MaxPlayers; i++)
            {
                homeNumbers[i].Text = state.HomeNumbers[i];
                homeNames[i].Text = state.HomePlayers[i];
                awayNumbers[i].Text = state.AwayNumbers[i];
                awayNames[i].Text = state.AwayPlayers[i];
            }
        }

        void SavePlayers()
        {
            for (int i = 0; i < MatchState.MaxPlayers; i++)
            {
                state.HomeNumbers[i] = homeNumbers[i].Text.Trim();
                state.HomePlayers[i] = homeNames[i].Text.Trim();
                state.AwayNumbers[i] = awayNumbers[i].Text.Trim();
                state.AwayPlayers[i] = awayNames[i].Text.Trim();
            }
            state.StatusText = "Составы обновлены";
            state.Notify();
        }
    }
}
