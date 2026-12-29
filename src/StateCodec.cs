using System;
using System.Globalization;
using System.Text;

namespace SportTabolo
{
    public static class StateCodec
    {
        public static string Encode(MatchState state)
        {
            StringBuilder sb = new StringBuilder();
            Write(sb, "Sport", ((int)state.Sport).ToString(CultureInfo.InvariantCulture));
            Write(sb, "Tournament", state.Tournament);
            Write(sb, "HomeName", state.HomeName);
            Write(sb, "AwayName", state.AwayName);
            Write(sb, "HomeShort", state.HomeShort);
            Write(sb, "AwayShort", state.AwayShort);
            Write(sb, "HomeColor", state.HomeColor.ToArgb().ToString(CultureInfo.InvariantCulture));
            Write(sb, "AwayColor", state.AwayColor.ToArgb().ToString(CultureInfo.InvariantCulture));
            Write(sb, "HomeScore", state.HomeScore.ToString(CultureInfo.InvariantCulture));
            Write(sb, "AwayScore", state.AwayScore.ToString(CultureInfo.InvariantCulture));
            Write(sb, "HomeSets", state.HomeSets.ToString(CultureInfo.InvariantCulture));
            Write(sb, "AwaySets", state.AwaySets.ToString(CultureInfo.InvariantCulture));
            Write(sb, "Period", state.Period.ToString(CultureInfo.InvariantCulture));
            Write(sb, "HomeTimeouts", state.HomeTimeouts.ToString(CultureInfo.InvariantCulture));
            Write(sb, "AwayTimeouts", state.AwayTimeouts.ToString(CultureInfo.InvariantCulture));
            Write(sb, "HomeFouls", state.HomeFouls.ToString(CultureInfo.InvariantCulture));
            Write(sb, "AwayFouls", state.AwayFouls.ToString(CultureInfo.InvariantCulture));
            Write(sb, "HomeSubs", state.HomeSubs.ToString(CultureInfo.InvariantCulture));
            Write(sb, "AwaySubs", state.AwaySubs.ToString(CultureInfo.InvariantCulture));
            Write(sb, "HomeServe", state.HomeServe ? "1" : "0");
            Write(sb, "PossessionHome", state.PossessionHome ? "1" : "0");
            Write(sb, "ClockMs", state.ClockMs.ToString(CultureInfo.InvariantCulture));
            Write(sb, "ClockRunning", state.ClockRunning ? "1" : "0");
            Write(sb, "ClockCountDown", state.ClockCountDown ? "1" : "0");
            Write(sb, "ShotClockMs", state.ShotClockMs.ToString(CultureInfo.InvariantCulture));
            Write(sb, "ShotClockRunning", state.ShotClockRunning ? "1" : "0");
            Write(sb, "ShowShotClock", state.ShowShotClock ? "1" : "0");
            Write(sb, "MatchOver", state.MatchOver ? "1" : "0");
            Write(sb, "StatusText", state.StatusText);
            Write(sb, "VolleyballSetPoints", state.VolleyballSetPoints.ToString(CultureInfo.InvariantCulture));
            Write(sb, "VolleyballTiePoints", state.VolleyballTiePoints.ToString(CultureInfo.InvariantCulture));
            Write(sb, "BasketballPeriodMinutes", state.BasketballPeriodMinutes.ToString(CultureInfo.InvariantCulture));
            Write(sb, "BasketballOtMinutes", state.BasketballOtMinutes.ToString(CultureInfo.InvariantCulture));
            Write(sb, "FutsalHalfMinutes", state.FutsalHalfMinutes.ToString(CultureInfo.InvariantCulture));
            Write(sb, "FutsalOtMinutes", state.FutsalOtMinutes.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < state.HomeSetPoints.Length; i++)
            {
                Write(sb, "HomeSet" + i.ToString(CultureInfo.InvariantCulture), state.HomeSetPoints[i].ToString(CultureInfo.InvariantCulture));
                Write(sb, "AwaySet" + i.ToString(CultureInfo.InvariantCulture), state.AwaySetPoints[i].ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static void Decode(MatchState state, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                Apply(state, line.Substring(0, eq), Unescape(line.Substring(eq + 1)));
            }
        }

        static void Apply(MatchState state, string key, string val)
        {
            if (key == "Sport")
            {
                int n;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                    state.Sport = (SportKind)n;
            }
            else if (key == "Tournament") state.Tournament = val;
            else if (key == "HomeName") state.HomeName = val;
            else if (key == "AwayName") state.AwayName = val;
            else if (key == "HomeShort") state.HomeShort = val;
            else if (key == "AwayShort") state.AwayShort = val;
            else if (key == "HomeColor") state.HomeColor = ParseColor(val, state.HomeColor);
            else if (key == "AwayColor") state.AwayColor = ParseColor(val, state.AwayColor);
            else if (key == "HomeScore") state.HomeScore = ParseInt(val, state.HomeScore);
            else if (key == "AwayScore") state.AwayScore = ParseInt(val, state.AwayScore);
            else if (key == "HomeSets") state.HomeSets = ParseInt(val, state.HomeSets);
            else if (key == "AwaySets") state.AwaySets = ParseInt(val, state.AwaySets);
            else if (key == "Period") state.Period = ParseInt(val, state.Period);
            else if (key == "HomeTimeouts") state.HomeTimeouts = ParseInt(val, state.HomeTimeouts);
            else if (key == "AwayTimeouts") state.AwayTimeouts = ParseInt(val, state.AwayTimeouts);
            else if (key == "HomeFouls") state.HomeFouls = ParseInt(val, state.HomeFouls);
            else if (key == "AwayFouls") state.AwayFouls = ParseInt(val, state.AwayFouls);
            else if (key == "HomeSubs") state.HomeSubs = ParseInt(val, state.HomeSubs);
            else if (key == "AwaySubs") state.AwaySubs = ParseInt(val, state.AwaySubs);
            else if (key == "HomeServe") state.HomeServe = val == "1";
            else if (key == "PossessionHome") state.PossessionHome = val == "1";
            else if (key == "ClockMs") state.ClockMs = ParseInt(val, state.ClockMs);
            else if (key == "ClockRunning") state.ClockRunning = val == "1";
            else if (key == "ClockCountDown") state.ClockCountDown = val == "1";
            else if (key == "ShotClockMs") state.ShotClockMs = ParseInt(val, state.ShotClockMs);
            else if (key == "ShotClockRunning") state.ShotClockRunning = val == "1";
            else if (key == "ShowShotClock") state.ShowShotClock = val == "1";
            else if (key == "MatchOver") state.MatchOver = val == "1";
            else if (key == "StatusText") state.StatusText = val;
            else if (key == "VolleyballSetPoints") state.VolleyballSetPoints = ParseInt(val, state.VolleyballSetPoints);
            else if (key == "VolleyballTiePoints") state.VolleyballTiePoints = ParseInt(val, state.VolleyballTiePoints);
            else if (key == "BasketballPeriodMinutes") state.BasketballPeriodMinutes = ParseInt(val, state.BasketballPeriodMinutes);
            else if (key == "BasketballOtMinutes") state.BasketballOtMinutes = ParseInt(val, state.BasketballOtMinutes);
            else if (key == "FutsalHalfMinutes") state.FutsalHalfMinutes = ParseInt(val, state.FutsalHalfMinutes);
            else if (key == "FutsalOtMinutes") state.FutsalOtMinutes = ParseInt(val, state.FutsalOtMinutes);
            else if (key.StartsWith("HomeSet"))
            {
                int idx;
                if (int.TryParse(key.Substring(7), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx) && idx >= 0 && idx < state.HomeSetPoints.Length)
                    state.HomeSetPoints[idx] = ParseInt(val, 0);
            }
            else if (key.StartsWith("AwaySet"))
            {
                int idx;
                if (int.TryParse(key.Substring(7), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx) && idx >= 0 && idx < state.AwaySetPoints.Length)
                    state.AwaySetPoints[idx] = ParseInt(val, 0);
            }
        }

        static System.Drawing.Color ParseColor(string val, System.Drawing.Color fallback)
        {
            int n;
            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                return System.Drawing.Color.FromArgb(n);
            return fallback;
        }

        static int ParseInt(string val, int fallback)
        {
            int n;
            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                return n;
            return fallback;
        }

        static void Write(StringBuilder sb, string key, string val)
        {
            if (val == null) val = "";
            sb.Append(key);
            sb.Append('=');
            sb.Append(Escape(val));
            sb.Append('\n');
        }

        static string Escape(string val)
        {
            return val.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        static string Unescape(string val)
        {
            return val.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\\\", "\\");
        }
    }
}
