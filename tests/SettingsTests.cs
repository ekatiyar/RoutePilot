using System;
using System.IO;
using GTA;
using NavAi;

class SettingsTests
{
    static int Main()
    {
        string previous = Environment.CurrentDirectory;
        string folder = Path.Combine(Path.GetTempPath(), "routepilot-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "scripts"));
        try
        {
            Environment.CurrentDirectory = folder;
            string path = NavigationSettings.Path;
            File.WriteAllText(path, "[Navigation]\nVolume = 31\nTraceRoute = True\n");
            var original = NavigationSettings.Current;
            File.WriteAllText(path, "[Navigation]\nVolume = 45\nTraceRoute = True\n");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-1));
            NavigationSettings.Save("Timing", "Standard");
            var saved = ScriptSettings.Load(path);
            if (saved.GetValue("Navigation", "Volume", 0) != 45 ||
                !saved.GetValue("Navigation", "TraceRoute", false) ||
                saved.GetValue("Navigation", "Timing", "") != "Standard")
                throw new Exception("Menu save lost external changes");
            Console.WriteLine("PASS preserve external changes on menu save");
            File.WriteAllText(path, "[Navigation]\nVolume = 19\nTraceRoute = True\n");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-2));
            NavigationSettings.Refresh(4999);
            if (NavigationSettings.Current.GetValue("Navigation", "Volume", 0) != 45) throw new Exception("Early refresh");
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                NavigationSettings.Refresh(5000);
            if (NavigationSettings.Current.GetValue("Navigation", "Volume", 0) != 45) throw new Exception("Locked file reset settings");
            NavigationSettings.Refresh(10000);
            if (NavigationSettings.Current.GetValue("Navigation", "Volume", 0) != 19) throw new Exception("No refresh");
            Console.WriteLine("PASS external settings refresh after locked file");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally
        {
            Environment.CurrentDirectory = previous;
            Directory.Delete(folder, true);
        }
    }
}
