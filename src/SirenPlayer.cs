using System;
using System.IO;
using System.Windows.Media;

namespace SportTabolo
{
    static class SirenPlayer
    {
        static MediaPlayer player;

        public static void Play()
        {
            string path = FindHorn();
            if (path == null)
                return;

            if (player != null)
            {
                player.Stop();
                player.Close();
            }

            player = new MediaPlayer();
            player.Volume = 1.0;
            player.MediaOpened += OnOpened;
            player.Open(new Uri(path));
        }

        static void OnOpened(object sender, EventArgs e)
        {
            MediaPlayer opened = sender as MediaPlayer;
            if (opened != null)
                opened.Play();
        }

        static string FindHorn()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string path = Path.Combine(dir, "air-horn-in-gym.mp3");
            if (File.Exists(path))
                return path;
            path = Path.Combine(dir, "assets", "air-horn-in-gym.mp3");
            if (File.Exists(path))
                return path;
            return null;
        }
    }
}
