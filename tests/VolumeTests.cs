using System;
using System.Collections.Generic;
using System.IO;
using NAudio.Wave;
using NavAi;

namespace GTA
{
    public class ScriptSettings
    {
        public static int Volume, Loads;
        public bool Save() {return true;}
        public static ScriptSettings Load(string path)
        {
            Loads++;
            return new ScriptSettings();
        }

        public void SetValue<T>(string section, string key, T value)
        {
            if (section == "Navigation" && key == "Volume") Volume = (int)(object)value;
        }
        public int GetValue(string section, string key, int fallback) =>
            section == "Navigation" && key == "Volume" ? Volume : -1;
    }
}

namespace NAudio.Wave
{
    public class AudioFileReader : IDisposable, ISampleProvider
    {
        public static readonly List<AudioFileReader> Opened = new List<AudioFileReader>();
        public float Volume;
        public string Path { get; }
        public int Disposals;
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
        public int Read(float[] buffer, int offset, int count) => 0;

        public AudioFileReader(string path)
        {
            if (System.IO.Path.GetFileNameWithoutExtension(path) == "routepilot_test_corrupt")
                throw new InvalidDataException("Unreadable clip");
            Path = path;
            Opened.Add(this);
        }

        public void Dispose() { Disposals++; }
    }

    public class WaveOutEvent : IDisposable
    {
        public static readonly List<WaveOutEvent> Created = new List<WaveOutEvent>();
        public static string NextFailure;
        public event EventHandler<StoppedEventArgs> PlaybackStopped;
        public AudioFileReader Reader;
        public int Plays, Stops, Disposals;
        public bool FailStop;
        private readonly string failure;

        public WaveOutEvent()
        {
            failure = NextFailure;
            NextFailure = null;
            Created.Add(this);
        }

        public void Init(ISampleProvider input)
        {
            Reader = (AudioFileReader)input;
            if (failure == "Init") throw new InvalidOperationException("Device initialization failed");
        }

        public void Play()
        {
            if (failure == "Play") throw new InvalidOperationException("Device playback failed");
            Plays++;
        }

        public void Stop()
        {
            Stops++;
            if (FailStop) throw new InvalidOperationException("Device stop failed");
            PlaybackStopped?.Invoke(this, new StoppedEventArgs());
        }

        public Action<Exception> CaptureCallback()
        {
            var callback = PlaybackStopped;
            return error => callback?.Invoke(this, new StoppedEventArgs(error));
        }

        public void Dispose() { Disposals++; }
    }
}

static class VolumeTests
{
    private const string Matched = "routepilot_test_matched";
    private const string Replacement = "routepilot_test_replacement";
    private const string Corrupt = "routepilot_test_corrupt";
    private const string Missing = "routepilot_test_missing";

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static string ClipPath(string clip, bool basic)
    {
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nav_audios");
        return basic ? Path.Combine(dir, clip + ".mp3") : Path.Combine(dir, "voice", clip + ".wav");
    }

    private static WaveOutEvent Latest() => WaveOutEvent.Created[WaveOutEvent.Created.Count - 1];

    private static void Disposed(WaveOutEvent output)
    {
        Check(output.Disposals == 1, "Output was not disposed exactly once");
        Check(output.Reader.Disposals == 1, "Reader was not disposed exactly once");
    }

    private static void VoiceSelectionVolumeAndFallback()
    {
        var audio = new AudioPlayer();
        foreach (bool basic in new[] { true, false, true })
        {
            audio.Basic = basic;
            foreach (int volume in new[] { 20, 0, 100 })
            {
                GTA.ScriptSettings.Volume = volume;
                audio.Play(Matched);
                var output = Latest();
                Check(output.Reader.Path == ClipPath(Matched, basic), "Wrong voice");
                Check(output.Reader.Volume == volume / 100f, "Wrong volume");
                Check(output.Plays == 1, "Clip did not play");
            }
            foreach (var clip in new[] { Missing, Corrupt })
            {
                var previous = Latest();
                audio.Play(clip, Matched);
                var fallback = Latest();
                Check(previous != fallback, "Fallback did not play");
                Check(fallback.Reader.Path == ClipPath(Matched, basic), "Wrong fallback tier");
                Disposed(previous);
            }
        }
        var final = Latest();
        audio.Stop();
        Disposed(final);
    }

    private static void PlaybackSettingsCache()
    {
        var audio = new AudioPlayer();
        audio.Play(Matched);
        int loads = GTA.ScriptSettings.Loads;
        audio.Play(Replacement);
        audio.Play(Matched);
        audio.Stop();
        Check(GTA.ScriptSettings.Loads == loads, "Clip playback reloaded settings");
    }

    private static void ReplacementAndLateCallbacks()
    {
        var audio = new AudioPlayer();
        audio.Play(Matched);
        var first = Latest();
        audio.Play(Missing);
        Disposed(first);
        audio.Play(Matched);
        first = Latest();
        var finishFirst = first.CaptureCallback();

        audio.Play(Replacement);
        var second = Latest();
        var finishSecond = second.CaptureCallback();
        Disposed(first);
        finishFirst(new InvalidOperationException("Late callback"));
        Check(second.Disposals == 0 && second.Reader.Disposals == 0, "Late callback disposed replacement audio");

        finishSecond(null);
        finishSecond(null);
        audio.Stop();
        Disposed(second);
    }

    private static void DeviceFailures()
    {
        var audio = new AudioPlayer();
        foreach (string failure in new[] { "Init", "Play" })
        {
            WaveOutEvent.NextFailure = failure;
            audio.Play(Matched);
            var failed = Latest();
            Disposed(failed);
            Check(failed.Plays == 0, "Failed clip played");
            audio.Stop();
            Disposed(failed);
        }

        audio.Play(Matched);
        var stopped = Latest();
        stopped.FailStop = true;
        audio.Stop();
        audio.Stop();
        Disposed(stopped);

        audio.Play(Replacement);
        var replacement = Latest();
        Check(replacement.Plays == 1, "Audio did not recover after device failure");
        replacement.CaptureCallback()(new InvalidOperationException("Playback failed"));
        Disposed(replacement);
        audio.Stop();
    }

    public static int Main()
    {
        var clips = new List<string>();
        try
        {
            foreach (bool basic in new[] { true, false })
            {
                foreach (string clip in new[] { Matched, Replacement, Corrupt })
                {
                    var path = ClipPath(clip, basic);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (new FileStream(path, FileMode.CreateNew)) {}
                    clips.Add(path);
                }
            }

            int failures = 0;
            foreach (Action test in new Action[] { VoiceSelectionVolumeAndFallback, PlaybackSettingsCache, ReplacementAndLateCallbacks, DeviceFailures })
            {
                try { test(); Console.WriteLine("PASS " + test.Method.Name); }
                catch (Exception ex) { Console.Error.WriteLine(test.Method.Name + ": " + ex.Message); failures++; }
            }
            return failures == 0 ? 0 : 1;
        }
        finally
        {
            foreach (string path in clips) File.Delete(path);
        }
    }
}
