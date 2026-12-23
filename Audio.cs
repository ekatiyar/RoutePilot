using System;
using System.IO;
using System.Threading;
using NAudio.Wave;

namespace NavAi
{
    public class AudioPlayer
    {
        internal bool Basic { get; set; }
        private Playback current;

        public void Play(string fileName, string fallback = null)
        {
            Stop();
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nav_audios");
            string path = Basic ? Path.Combine(dir, fileName + ".mp3")
                                : Path.Combine(dir, "voice", fileName + ".wav");
            if (File.Exists(path))
            {
                var clip = new Playback();
                try
                {
                    int volume = NavigationSettings.Current.GetValue("Navigation", "Volume", 20);
                    clip.Reader = new AudioFileReader(path);
                    clip.Reader.Volume = Math.Max(0, Math.Min(100, volume)) / 100f;
                    clip.Output = new WaveOutEvent();
                    clip.Output.Init(clip.Reader);
                    clip.Output.PlaybackStopped += (sender, args) =>
                    {
                        if (Interlocked.CompareExchange(ref current, null, clip) != clip) return;
                        clip.Close(false);
                        if (args.Exception != null) Diagnostics.Report("playback", args.Exception);
                    };
                    current = clip;
                    clip.Output.Play();
                    return;
                }
                catch (Exception ex)
                {
                    Interlocked.CompareExchange(ref current, null, clip);
                    clip.Close(false);
                    Diagnostics.Report("audio", ex);
                }
            }
            else Diagnostics.Report("missing clip", new FileNotFoundException(path));
            if (fallback != null) Play(fallback);
        }

        public void Stop() => Interlocked.Exchange(ref current, null)?.Close(true);

        private sealed class Playback
        {
            internal WaveOutEvent Output;
            internal AudioFileReader Reader;
            private int closed;

            internal void Close(bool stop)
            {
                if (Interlocked.Exchange(ref closed, 1) != 0) return;
                try { if (stop) Output?.Stop(); }
                catch (Exception ex) { Diagnostics.Report("stop", ex); }
                try { Output?.Dispose(); }
                catch (Exception ex) { Diagnostics.Report("output", ex); }
                try { Reader?.Dispose(); }
                catch (Exception ex) { Diagnostics.Report("reader", ex); }
            }
        }
    }
}
