using System;
using System.Drawing;
using System.IO;

namespace SportTabolo
{
    public enum SportKind
    {
        Volleyball = 0,
        Basketball = 1,
        Futsal = 2
    }

    public sealed class MatchState
    {
        public SportKind Sport;
        public string Tournament;
        public string HomeName;
        public string AwayName;
        public string HomeShort;
        public string AwayShort;
        public Color HomeColor;
        public Color AwayColor;
        public string HomeLogoPath;
        public string AwayLogoPath;
        public string BackgroundPath;
        public string TournamentLogoPath;
        public const int MaxPlayers = 14;
        public string[] HomeNumbers;
        public string[] HomePlayers;
        public string[] AwayNumbers;
        public string[] AwayPlayers;

        public int HomeScore;
        public int AwayScore;
        public int HomeSets;
        public int AwaySets;
        public int Period;
        public int[] HomeSetPoints;
        public int[] AwaySetPoints;

        public int HomeTimeouts;
        public int AwayTimeouts;
        public int HomeFouls;
        public int AwayFouls;
        public int HomeSubs;
        public int AwaySubs;

        public bool HomeServe;
        public bool PossessionHome;

        public int ClockMs;
        public bool ClockRunning;
        public bool ClockCountDown;
        public int PeriodLengthMs;

        public int ShotClockMs;
        public bool ShotClockRunning;
        public bool ShowShotClock;

        public int VolleyballSetPoints;
        public int VolleyballTiePoints;
        public int VolleyballSetsToWin;
        public int BasketballPeriodMinutes;
        public int BasketballOtMinutes;
        public int FutsalHalfMinutes;
        public int FutsalOtMinutes;

        public bool MatchOver;
        public string StatusText;

        public event EventHandler Changed;

        public MatchState()
        {
            HomeSetPoints = new int[7];
            AwaySetPoints = new int[7];
            Tournament = "Турнир";
            HomeName = "Хозяева";
            AwayName = "Гости";
            HomeShort = "ХОЗ";
            AwayShort = "ГОС";
            HomeColor = Color.FromArgb(220, 56, 56);
            AwayColor = Color.FromArgb(48, 120, 220);
            HomeLogoPath = "";
            AwayLogoPath = "";
            BackgroundPath = "";
            TournamentLogoPath = "";
            HomeNumbers = EmptyPlayers();
            HomePlayers = EmptyPlayers();
            AwayNumbers = EmptyPlayers();
            AwayPlayers = EmptyPlayers();
            VolleyballSetPoints = 25;
            VolleyballTiePoints = 15;
            VolleyballSetsToWin = 3;
            BasketballPeriodMinutes = 10;
            BasketballOtMinutes = 5;
            FutsalHalfMinutes = 20;
            FutsalOtMinutes = 5;
            ShowShotClock = true;
            StatusText = "Готово";
            ApplySportDefaults(SportKind.Volleyball, true);
        }

        public MatchState Clone()
        {
            MatchState c = new MatchState();
            c.CopyFrom(this);
            return c;
        }

        public void CopyFrom(MatchState s)
        {
            Sport = s.Sport;
            Tournament = s.Tournament;
            HomeName = s.HomeName;
            AwayName = s.AwayName;
            HomeShort = s.HomeShort;
            AwayShort = s.AwayShort;
            HomeColor = s.HomeColor;
            AwayColor = s.AwayColor;
            HomeLogoPath = s.HomeLogoPath;
            AwayLogoPath = s.AwayLogoPath;
            BackgroundPath = s.BackgroundPath;
            TournamentLogoPath = s.TournamentLogoPath;
            HomeNumbers = CopyPlayers(s.HomeNumbers);
            HomePlayers = CopyPlayers(s.HomePlayers);
            AwayNumbers = CopyPlayers(s.AwayNumbers);
            AwayPlayers = CopyPlayers(s.AwayPlayers);
            HomeScore = s.HomeScore;
            AwayScore = s.AwayScore;
            HomeSets = s.HomeSets;
            AwaySets = s.AwaySets;
            Period = s.Period;
            HomeSetPoints = (int[])s.HomeSetPoints.Clone();
            AwaySetPoints = (int[])s.AwaySetPoints.Clone();
            HomeTimeouts = s.HomeTimeouts;
            AwayTimeouts = s.AwayTimeouts;
            HomeFouls = s.HomeFouls;
            AwayFouls = s.AwayFouls;
            HomeSubs = s.HomeSubs;
            AwaySubs = s.AwaySubs;
            HomeServe = s.HomeServe;
            PossessionHome = s.PossessionHome;
            ClockMs = s.ClockMs;
            ClockRunning = s.ClockRunning;
            ClockCountDown = s.ClockCountDown;
            PeriodLengthMs = s.PeriodLengthMs;
            ShotClockMs = s.ShotClockMs;
            ShotClockRunning = s.ShotClockRunning;
            ShowShotClock = s.ShowShotClock;
            VolleyballSetPoints = s.VolleyballSetPoints;
            VolleyballTiePoints = s.VolleyballTiePoints;
            VolleyballSetsToWin = s.VolleyballSetsToWin;
            BasketballPeriodMinutes = s.BasketballPeriodMinutes;
            BasketballOtMinutes = s.BasketballOtMinutes;
            FutsalHalfMinutes = s.FutsalHalfMinutes;
            FutsalOtMinutes = s.FutsalOtMinutes;
            MatchOver = s.MatchOver;
            StatusText = s.StatusText;
        }

        public void Notify()
        {
            if (Changed != null)
                Changed(this, EventArgs.Empty);
        }

        public void ApplySportDefaults(SportKind sport, bool resetMatch)
        {
            Sport = sport;
            if (sport == SportKind.Volleyball)
            {
                ClockCountDown = false;
                if (resetMatch) ShowShotClock = false;
                PeriodLengthMs = 0;
            }
            else if (sport == SportKind.Basketball)
            {
                ClockCountDown = true;
                if (resetMatch) ShowShotClock = true;
                PeriodLengthMs = BasketballPeriodMinutes * 60 * 1000;
            }
            else
            {
                ClockCountDown = true;
                if (resetMatch) ShowShotClock = false;
                PeriodLengthMs = FutsalHalfMinutes * 60 * 1000;
            }
            if (resetMatch)
                ResetMatch();
            else
                Notify();
        }

        public void ResetMatch()
        {
            HomeScore = 0;
            AwayScore = 0;
            HomeSets = 0;
            AwaySets = 0;
            Period = 1;
            HomeSetPoints = new int[7];
            AwaySetPoints = new int[7];
            HomeServe = true;
            PossessionHome = true;
            ClockRunning = false;
            ShotClockRunning = false;
            ShotClockMs = 24000;
            MatchOver = false;
            ResetPeriodStats();
            ResetClock();
            StatusText = "Новый матч: " + SportTitle();
            Notify();
        }

        public void ResetPeriodStats()
        {
            if (Sport == SportKind.Volleyball)
            {
                HomeTimeouts = 2;
                AwayTimeouts = 2;
                HomeFouls = 0;
                AwayFouls = 0;
                HomeSubs = 0;
                AwaySubs = 0;
            }
            else if (Sport == SportKind.Basketball)
            {
                if (Period <= 2)
                {
                    HomeTimeouts = 2;
                    AwayTimeouts = 2;
                }
                else
                {
                    HomeTimeouts = 3;
                    AwayTimeouts = 3;
                }
                HomeFouls = 0;
                AwayFouls = 0;
            }
            else
            {
                HomeTimeouts = 1;
                AwayTimeouts = 1;
                HomeFouls = 0;
                AwayFouls = 0;
            }
        }

        public void ResetClock()
        {
            ClockRunning = false;
            ShotClockRunning = false;
            if (Sport == SportKind.Volleyball)
                ClockMs = 0;
            else
                ClockMs = CurrentPeriodLengthMs();
            ShotClockMs = 24000;
        }

        public int CurrentPeriodLengthMs()
        {
            if (Sport == SportKind.Basketball)
            {
                if (Period >= 5)
                    return BasketballOtMinutes * 60 * 1000;
                return BasketballPeriodMinutes * 60 * 1000;
            }
            if (Sport == SportKind.Futsal)
            {
                if (Period >= 3)
                    return FutsalOtMinutes * 60 * 1000;
                return FutsalHalfMinutes * 60 * 1000;
            }
            return 0;
        }

        public string SportTitle()
        {
            if (Sport == SportKind.Volleyball) return "ВОЛЕЙБОЛ";
            if (Sport == SportKind.Basketball) return "БАСКЕТБОЛ";
            return "ФУТЗАЛ";
        }

        public string PeriodTitle()
        {
            if (Sport == SportKind.Volleyball)
            {
                if (MatchOver) return "МАТЧ ОКОНЧЕН";
                return "СЕТ " + Period.ToString();
            }
            if (Sport == SportKind.Basketball)
            {
                if (Period <= 4) return Period.ToString() + " ЧЕТВЕРТЬ";
                if (Period == 5) return "ОВЕРТАЙМ";
                return "ОТ " + (Period - 4).ToString();
            }
            if (Period == 1) return "1 ТАЙМ";
            if (Period == 2) return "2 ТАЙМ";
            if (Period == 3) return "ДОП. ВРЕМЯ";
            return "ПЕНАЛЬТИ";
        }

        public string FormatClock()
        {
            int ms = ClockMs;
            if (ms < 0) ms = 0;
            int totalSec = ms / 1000;
            int tenths = (ms % 1000) / 100;
            if (Sport != SportKind.Volleyball && ClockCountDown && ms < 60000)
                return string.Format("{0}.{1}", totalSec, tenths);
            int m = totalSec / 60;
            int s = totalSec % 60;
            return string.Format("{0:00}:{1:00}", m, s);
        }

        public string FormatShotClock()
        {
            int ms = ShotClockMs;
            if (ms < 0) ms = 0;
            if (ms < 5000)
                return string.Format("{0}.{1}", ms / 1000, (ms % 1000) / 100);
            return ((ms + 999) / 1000).ToString();
        }

        public int VolleyballTarget()
        {
            if (Period >= 5)
                return VolleyballTiePoints;
            return VolleyballSetPoints;
        }

        public bool VolleyballSetReady()
        {
            if (Sport != SportKind.Volleyball || MatchOver)
                return false;
            int target = VolleyballTarget();
            int high = HomeScore > AwayScore ? HomeScore : AwayScore;
            int gap = HomeScore > AwayScore ? HomeScore - AwayScore : AwayScore - HomeScore;
            return high >= target && gap >= 2;
        }

        public void AddPoints(bool home, int points)
        {
            if (points == 0)
                return;
            if (MatchOver)
            {
                StatusText = "Матч окончен. Начните новый матч.";
                Notify();
                return;
            }
            if (Sport == SportKind.Volleyball && points > 0 && VolleyballSetReady())
            {
                StatusText = "Разница 2 очка. Можно перейти на следующий период.";
                Notify();
                return;
            }
            if (home)
                HomeScore = Math.Max(0, HomeScore + points);
            else
                AwayScore = Math.Max(0, AwayScore + points);

            if (Sport == SportKind.Volleyball && points > 0)
                HomeServe = home;
            else if (Sport == SportKind.Basketball && points > 0)
            {
                ShotClockMs = 24000;
                ShotClockRunning = ClockRunning;
            }

            StatusText = (home ? HomeName : AwayName) + " +" + points.ToString();
            Notify();
        }

        public void TryFinishVolleyballSet()
        {
            int target = VolleyballTarget();
            bool homeWin = HomeScore >= target && HomeScore - AwayScore >= 2;
            bool awayWin = AwayScore >= target && AwayScore - HomeScore >= 2;
            if (!homeWin && !awayWin)
                return;

            int idx = Period - 1;
            if (idx >= 0 && idx < HomeSetPoints.Length)
            {
                HomeSetPoints[idx] = HomeScore;
                AwaySetPoints[idx] = AwayScore;
            }
            if (homeWin) HomeSets++;
            else AwaySets++;

            StatusText = "Сет " + Period.ToString() + " завершён " + HomeScore.ToString() + ":" + AwayScore.ToString();

            if (HomeSets >= VolleyballSetsToWin || AwaySets >= VolleyballSetsToWin)
            {
                MatchOver = true;
                ClockRunning = false;
                StatusText = "Матч окончен " + HomeSets.ToString() + ":" + AwaySets.ToString();
                return;
            }

            Period++;
            HomeScore = 0;
            AwayScore = 0;
            HomeServe = !HomeServe;
            ResetPeriodStats();
        }

        public void AwardVolleyballSet(bool home)
        {
            if (Sport != SportKind.Volleyball || MatchOver)
                return;

            int idx = Period - 1;
            if (idx >= 0 && idx < HomeSetPoints.Length)
            {
                HomeSetPoints[idx] = HomeScore;
                AwaySetPoints[idx] = AwayScore;
            }
            if (home) HomeSets++;
            else AwaySets++;

            StatusText = (home ? HomeName : AwayName) + " взяли партию " + HomeScore.ToString() + ":" + AwayScore.ToString();
            HomeScore = 0;
            AwayScore = 0;
            Period++;
            HomeServe = !HomeServe;
            ResetPeriodStats();
            Notify();
        }

        public void NextPeriod()
        {
            if (Sport == SportKind.Volleyball)
            {
                if (MatchOver) return;
                int idx = Period - 1;
                if (idx >= 0 && idx < HomeSetPoints.Length)
                {
                    HomeSetPoints[idx] = HomeScore;
                    AwaySetPoints[idx] = AwayScore;
                }
                if (HomeScore > AwayScore) HomeSets++;
                else if (AwayScore > HomeScore) AwaySets++;
                if (HomeSets >= VolleyballSetsToWin || AwaySets >= VolleyballSetsToWin)
                {
                    MatchOver = true;
                    ClockRunning = false;
                    StatusText = "Матч окончен " + HomeSets.ToString() + ":" + AwaySets.ToString();
                    Notify();
                    return;
                }
                Period++;
                HomeScore = 0;
                AwayScore = 0;
                ResetPeriodStats();
                StatusText = "Сет " + Period.ToString();
                Notify();
                return;
            }

            ClockRunning = false;
            ShotClockRunning = false;
            if (Sport == SportKind.Basketball)
            {
                if (Period < 4) Period++;
                else Period++;
                if (Period == 3)
                {
                    HomeTimeouts = 3;
                    AwayTimeouts = 3;
                }
                HomeFouls = 0;
                AwayFouls = 0;
            }
            else
            {
                if (Period < 4) Period++;
                ResetPeriodStats();
            }
            ResetClock();
            StatusText = PeriodTitle();
            Notify();
        }

        public void UseTimeout(bool home)
        {
            if (home)
            {
                if (HomeTimeouts <= 0) return;
                HomeTimeouts--;
            }
            else
            {
                if (AwayTimeouts <= 0) return;
                AwayTimeouts--;
            }
            ClockRunning = false;
            ShotClockRunning = false;
            StatusText = "Тайм-аут: " + (home ? HomeName : AwayName);
            Notify();
        }

        public int MaxTimeouts()
        {
            if (Sport == SportKind.Volleyball)
                return 2;
            if (Sport == SportKind.Basketball)
                return Period <= 2 ? 2 : 3;
            return 1;
        }

        public void RestoreTimeout(bool home)
        {
            int max = MaxTimeouts();
            if (home)
            {
                if (HomeTimeouts >= max) return;
                HomeTimeouts++;
            }
            else
            {
                if (AwayTimeouts >= max) return;
                AwayTimeouts++;
            }
            StatusText = "Тайм-аут возвращён: " + (home ? HomeName : AwayName);
            Notify();
        }

        public void AddSub(bool home, int delta)
        {
            if (home)
                HomeSubs = Math.Max(0, Math.Min(6, HomeSubs + delta));
            else
                AwaySubs = Math.Max(0, Math.Min(6, AwaySubs + delta));
            StatusText = "Замена: " + (home ? HomeName : AwayName);
            Notify();
        }

        public void AddFoul(bool home, int delta)
        {
            if (home)
                HomeFouls = Math.Max(0, HomeFouls + delta);
            else
                AwayFouls = Math.Max(0, AwayFouls + delta);
            StatusText = "Фол: " + (home ? HomeName : AwayName);
            Notify();
        }

        public void Tick(int elapsedMs)
        {
            if (AdvanceClock(elapsedMs))
                Notify();
        }

        public bool AdvanceClock(int elapsedMs)
        {
            if (elapsedMs <= 0)
                return false;
            bool changed = false;
            if (ClockRunning)
            {
                if (ClockCountDown)
                {
                    ClockMs -= elapsedMs;
                    if (ClockMs <= 0)
                    {
                        ClockMs = 0;
                        ClockRunning = false;
                        ShotClockRunning = false;
                        StatusText = "Время периода истекло";
                    }
                }
                else
                {
                    ClockMs += elapsedMs;
                }
                changed = true;
            }
            if (ShowShotClock && ShotClockRunning)
            {
                ShotClockMs -= elapsedMs;
                if (ShotClockMs <= 0)
                {
                    ShotClockMs = 0;
                    ShotClockRunning = false;
                    StatusText = "Атака 24 секунды истекла";
                }
                changed = true;
            }
            return changed;
        }

        public void SwapSides()
        {
            Swap(ref HomeName, ref AwayName);
            Swap(ref HomeShort, ref AwayShort);
            Swap(ref HomeLogoPath, ref AwayLogoPath);
            Color tc = HomeColor; HomeColor = AwayColor; AwayColor = tc;
            int ti = HomeScore; HomeScore = AwayScore; AwayScore = ti;
            ti = HomeSets; HomeSets = AwaySets; AwaySets = ti;
            ti = HomeTimeouts; HomeTimeouts = AwayTimeouts; AwayTimeouts = ti;
            ti = HomeFouls; HomeFouls = AwayFouls; AwayFouls = ti;
            ti = HomeSubs; HomeSubs = AwaySubs; AwaySubs = ti;
            string[] nums = HomeNumbers; HomeNumbers = AwayNumbers; AwayNumbers = nums;
            string[] names = HomePlayers; HomePlayers = AwayPlayers; AwayPlayers = names;
            int[] tp = HomeSetPoints; HomeSetPoints = AwaySetPoints; AwaySetPoints = tp;
            HomeServe = !HomeServe;
            PossessionHome = !PossessionHome;
            StatusText = "Стороны поменяны";
            Notify();
        }

        static void Swap(ref string a, ref string b)
        {
            string t = a; a = b; b = t;
        }

        public static string[] EmptyPlayers()
        {
            string[] items = new string[MaxPlayers];
            for (int i = 0; i < items.Length; i++)
                items[i] = "";
            return items;
        }

        static string[] CopyPlayers(string[] src)
        {
            string[] items = EmptyPlayers();
            if (src == null)
                return items;
            int n = Math.Min(items.Length, src.Length);
            for (int i = 0; i < n; i++)
                items[i] = src[i] == null ? "" : src[i];
            return items;
        }

        public string ResolveBackgroundPath()
        {
            if (!string.IsNullOrEmpty(BackgroundPath) && File.Exists(BackgroundPath))
                return BackgroundPath;
            string besideExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pursport-background.jpg");
            if (File.Exists(besideExe))
                return besideExe;
            string assets = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "assets", "pursport-background.jpg"));
            if (File.Exists(assets))
                return assets;
            return "";
        }

        public bool HomeInBonus()
        {
            if (Sport == SportKind.Basketball)
                return AwayFouls >= 5;
            if (Sport == SportKind.Futsal)
                return AwayFouls >= 5;
            return false;
        }

        public bool AwayInBonus()
        {
            if (Sport == SportKind.Basketball)
                return HomeFouls >= 5;
            if (Sport == SportKind.Futsal)
                return HomeFouls >= 5;
            return false;
        }
    }
}
