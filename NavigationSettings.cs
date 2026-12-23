using System;
using System.Collections.Generic;
using System.IO;
using GTA;

namespace NavAi
{
    internal static class NavigationSettings
    {
        internal const string Path = @"scripts\RoutePilot.ini";
        private static DateTime modified;
        private static int lastCheck;
        internal static ScriptSettings Current { get; private set; }

        static NavigationSettings()
        {
            Refresh(0);
            if (Current == null) Current = ScriptSettings.Load("");
        }

        internal static void Refresh(int now)
        {
            if (Current != null && unchecked((uint)(now - lastCheck)) < 5000) return;
            lastCheck = now;
            try { ReloadIfChanged(); }
            catch (Exception ex) { Diagnostics.Report("settings", ex); }
        }

        private static void ReloadIfChanged()
        {
            DateTime stamp = File.GetLastWriteTimeUtc(Path);
            if (stamp == modified) return;
            if (!File.Exists(Path))
            {
                if (Current != null) throw new IOException("RoutePilot.ini unavailable");
                Current = ScriptSettings.Load(Path);
            }
            else
            {
                // ScriptSettings silently returns defaults when another writer holds the file.
                using (var file = File.Open(Path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (file.Length == 0) throw new IOException("Empty RoutePilot.ini");
                    Current = ScriptSettings.Load(Path);
                }
            }
            modified = stamp;
        }

        internal static void Save<T>(string key, T value)
        {
            ReloadIfChanged();
            Current.SetValue("Navigation", key, value);
            if (!Current.Save()) throw new IOException("Cannot save RoutePilot.ini");
            modified = File.GetLastWriteTimeUtc(Path);
        }
    }

    internal static class Diagnostics
    {
        private static readonly Dictionary<string, DateTime> last = new Dictionary<string, DateTime>();

        internal static bool Report(string source, Exception error)
        {
            lock (last)
            {
                var now = DateTime.UtcNow;
                if (last.TryGetValue(source, out var previous) && (now - previous).TotalSeconds < 30) return false;
                last[source] = now;
                try
                {
                    File.AppendAllText(@"scripts\RoutePilot.errors.log", now.ToString("O") + " " + source + " " + error + Environment.NewLine);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return true;
            }
        }
    }
}
