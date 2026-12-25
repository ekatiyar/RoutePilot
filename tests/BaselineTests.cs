using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.Math;
using NavAi;

namespace GTA.Math
{
    public struct Vector3
    {
        public float X, Y, Z;
    }
}

namespace LemonUI.Menus {}

namespace GTA.UI
{
    public static class Screen
    {
        public static void ShowSubtitle(string message, int duration)
        {
            throw new InvalidOperationException(message);
        }
    }
}

namespace GTA
{
    public class Script
    {
        public event EventHandler Tick;
        public event EventHandler Aborted;
        public int Interval { get; set; }
        public void Abort() => Aborted?.Invoke(this, EventArgs.Empty);

        public void Step(int milliseconds)
        {
            Game.GameTime += milliseconds;
            Tick(this, EventArgs.Empty);
        }
    }

    public static class Game
    {
        public static int GameTime;
        public static readonly Player Player = new Player();
    }

    public class Player
    {
        public readonly Ped Character = new Ped();
    }

    public class Ped
    {
        public Vehicle CurrentVehicle;
        public bool IsInVehicle() { return CurrentVehicle != null; }
    }

    public enum VehicleClass { Sedans, Coupes, SUVs, Sports, Super, SportsClassics, OffRoad, Compacts, Muscle }
    public enum VehicleHash { Unknown, Buffalo2, Tailgater, Bodhi2, Sultan, Primo, Emperor, Emperor2 }
    public struct Model { public int Hash; }

    public class Vehicle
    {
        public VehicleClass ClassType;
        public Model Model;
        public float Speed = 11, Heading;
        public Vector3 Position;
        public bool IsAircraft;
        public bool IsBicycle;
        public bool IsMotorcycle;
        public bool IsBoat;
    }

    public static class World
    {
        public static Blip WaypointBlip;
    }

    public class Blip
    {
        public Vector3 Position;
        public bool Exists() { return true; }
    }

    public class ScriptSettings
    {
        public static bool VoiceEnabled, TraceEnabled;
        public static int Loads;
        public static string Tier, Timing;
        public string GetValue(string section, string key, string fallback) =>
            (key == "Tier" ? Tier : Timing) ?? fallback;
        public bool Save() {return true;}
        public static ScriptSettings Load(string path)
        {
            Loads++;
            return new ScriptSettings();
        }

        public void SetValue<T>(string section, string key, T value)
        {
            if (section == "Navigation" && key == "VoiceAnnouncements") VoiceEnabled = (bool)(object)value;
        }

        public bool GetValue(string section, string key, bool fallback)
        {
            if (section != "Navigation") return fallback;
            if (key == "VoiceAnnouncements") return VoiceEnabled;
            if (key == "TraceRoute") return TraceEnabled;
            return fallback;
        }
    }
}

namespace NavAi
{
    public class GPS
    {
        public static NavigationInfo NextTurn;
        public static float DestinationX;

        public NavigationInfo GetTurn(Vector3 destination)
        {
            DestinationX = destination.X;
            return NextTurn;
        }
    }

    public class Menu
    {
        public void Process() {}
    }

    public class AudioPlayer
    {
        public static readonly List<string> Clips = new List<string>();
        public static bool Stopped, LastBasic;
        public bool Basic { get; set; }
        public void Stop() { Stopped = true; }
        public void Play(string clip, string fallback = null) { LastBasic = Basic; Clips.Add(clip); }
    }
}

public static class BaselineTests
{
    private static void Expect(params string[] expected)
    {
        string actual = String.Join(", ", AudioPlayer.Clips);
        string wanted = String.Join(", ", expected);
        if (actual != wanted)
            throw new InvalidOperationException("Expected [" + wanted + "], got [" + actual + "]");
        AudioPlayer.Clips.Clear();
    }

    private static Script Create(Vehicle vehicle)
    {
        Game.GameTime = 0;
        Game.Player.Character.CurrentVehicle = vehicle;
        ScriptSettings.VoiceEnabled = true;
        World.WaypointBlip = null;
        GPS.NextTurn = null;
        AudioPlayer.Clips.Clear();
        return new NavAi.Main();
    }

    private static void Input(Script script, int turn, float distance)
    {
        GPS.NextTurn = new NavigationInfo { Turn = turn, Distance = distance };
        script.Step(500);
    }

    private static void AdjacentLefts()
    {
        var nav = new NavigationManager();
        nav.Reset();
        var first = new Vector3 { X=2808.9f, Y=4410.9f, Z=48 };
        var second = new Vector3 { X=2775.7f, Y=4404.3f, Z=48 };
        nav.Update(new NavigationInfo { Turn=3, Distance=107.4f, Corner=first }, 41.3f);
        Game.GameTime += 3234;
        nav.Update(new NavigationInfo { Turn=3, Distance=16.5f, Corner=first }, 21.8f);
        Game.GameTime += 1060;
        nav.Update(new NavigationInfo { Turn=3, Distance=17.9f, Corner=second }, 17);
        Expect("turn_left", "turn_left");
    }

    private static void SharpTurns()
    {
        foreach (var code in new[] { 6, 7 })
        {
            var script = Create(new Vehicle { Speed=44.9f, ClassType=VehicleClass.Super });
            World.WaypointBlip = new Blip();
            Input(script, code, 182.7f);
            Input(script, code, 160);
            Expect();
            Input(script, code, 137);
            Expect(code == 6 ? "turn_left" : "turn_right");
            Game.GameTime += 1700;
            Input(script, code, 63);
            Expect();
        }
    }

    private static void RecordedAdvances()
    {
        var nav = new NavigationManager();
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=4, Distance=217.7f }, 41.8f);
        Expect();
        Game.GameTime += 2600;
        nav.Update(new NavigationInfo { Turn=4, Distance=110 }, 40);
        Expect("turn_right");
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=3, Distance=122.5f }, 26.8f);
        Expect("turn_left_100");
        Game.GameTime += 2700;
        nav.Update(new NavigationInfo { Turn=3, Distance=51 }, 26);
        Expect("turn_left");
    }

    private static void HighwayLookahead()
    {
        Function.Available = true;
        Function.Earlier = 66;
        Function.Target = 194;
        Function.BendAt = 280;
        var script = Create(new Vehicle { Speed=40 });
        World.WaypointBlip = new Blip();
        Input(script, 2, 0);
        Expect();
        Input(script, 2, 0);
        Expect("turn_right_300");
        Function.Available = false;
        Function.Earlier = 0;
        Function.Target = 256;
        Function.BendAt = 80;
    }

    private static void JunctionGeometry()
    {
        Function.Available = true;
        foreach (int code in new[] {6, 7})
        {
            Function.BendAt = 40;
            var script = Create(new Vehicle { Speed=18 });
            World.WaypointBlip = new Blip();
            Input(script, code, 39.8f);
            Input(script, code, 31);
            Expect("turn_right");
        }
        Function.BendAt = 80;
        Function.Available = false;
    }

    private static void SlowTraffic()
    {
        var nav = new NavigationManager();
        nav.Reset();
        foreach (float d in new[] {300f, 200, 100, 30, 17})
            nav.Update(new NavigationInfo { Turn=4, Distance=d }, 5);
        Expect();
        nav.Update(new NavigationInfo { Turn=4, Distance=11 }, 5);
        Expect("turn_right");
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=3, Distance=9 }, 0);
        Expect();
    }

    private static void RecordedBraking()
    {
        var nav = new NavigationManager();
        Game.GameTime=492916;
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=4, Distance=70.6f }, 22);
        Expect("turn_right");
        Game.GameTime=496835;
        nav.Update(new NavigationInfo { Turn=4, Distance=30.2f }, .7f);
        Game.GameTime=498927;
        nav.Update(new NavigationInfo { Turn=4, Distance=25.8f }, 6.7f);
        Expect();
        Game.GameTime+=1500;
        nav.Update(new NavigationInfo { Turn=4, Distance=15 }, 7);
        Game.GameTime+=7000;
        nav.Update(new NavigationInfo { Turn=4, Distance=8 }, 3);
        Expect("turn_right");
    }

    private static void MissedFinal()
    {
        var nav = new NavigationManager();
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=3, Distance=100 }, 15);
        Game.GameTime+=6000;
        nav.Update(new NavigationInfo { Turn=3, Distance=40 }, 7);
        Game.GameTime+=3000;
        nav.Update(new NavigationInfo { Turn=3, Distance=100 }, 15);
        Expect("turn_left_100", "turn_left_100");
    }

    private static void TightTurns()
    {
        var script = Create(new Vehicle { Speed=20 });
        World.WaypointBlip = new Blip();
        Input(script, 3, 55);
        Input(script, 3, 14);
        Input(script, 3, 75);
        Input(script, 3, 65);
        Input(script, 3, 55);
        Expect("turn_left", "turn_left");
    }

    private static void StraightBeforeTurn()
    {
        var script = Create(new Vehicle { Speed=30 });
        World.WaypointBlip = new Blip();
        for (int i=0; i<12; i++) Input(script, 2, 0);
        Input(script, 4, 97);
        Expect("turn_right");
    }

    private static void Overrides()
    {
        foreach (var timing in new[] { "Standard", "Early", "Earlier", "invalid" })
        {
            ScriptSettings.Timing = timing;
            var script = Create(new Vehicle { Speed=30 });
            World.WaypointBlip = new Blip();
            Input(script, 3, 120);
            if (timing == "Earlier") Expect("turn_left");
            else
            {
                Expect();
                Input(script, 3, 95);
                if (timing == "Standard") { Expect(); Input(script, 3, 73); }
                Expect("turn_left");
            }
        }
        ScriptSettings.Timing = null;
    }

    private static void FastApproach()
    {
        var car = new Vehicle { Speed=35.3f };
        var script = Create(car);
        World.WaypointBlip = new Blip();
        Input(script, 3, 93.7f);
        Expect("turn_left");
        Input(script, 3, 75.6f);
        Input(script, 3, 59);
        Input(script, 3, 42);
        Expect();
        script = Create(car);
        World.WaypointBlip = new Blip();
        Input(script, 4, 205);
        Expect();
        for (int i=1; i<=6; i++) Input(script, 4, 205-17*i);
        Expect("turn_right");
    }

    private static void EarlyGeometry()
    {
        Function.Available = true;
        Function.BendAt = 290;
        Function.Earlier = 256;
        var script = Create(new Vehicle { Speed=32 });
        World.WaypointBlip = new Blip();
        Input(script, 2, 0);
        Expect();
        Input(script, 2, 0);
        Expect("turn_right_300");
        Input(script, 2, 0);
        Expect();
        Function.Earlier = 0;
        Function.Available = false;
        Function.BendAt = 80;
    }

    private static void SharedGuidance()
    {
        var car = new Vehicle { Speed = 12 };
        var script = Create(car);
        World.WaypointBlip = new Blip { Position = new Vector3 { X = 400 } };
        Input(script, 4, 46);
        Expect();
        Input(script, 4, 25);
        Input(script, 3, 24);
        Input(script, 4, 18);
        Expect("turn_right");
        AudioPlayer.Stopped = false;
        World.WaypointBlip = null;
        script.Step(500);
        Expect();
        if (!AudioPlayer.Stopped) throw new Exception("Cancel should stop speech");
        World.WaypointBlip = new Blip();
        Input(script, 3, 95);
        Expect("turn_left_100");
        AudioPlayer.Stopped = false;
        ScriptSettings.VoiceEnabled = false;
        script.Step(500);
        if (!AudioPlayer.Stopped) throw new Exception("Mute should stop speech");
    }

    private static void QuietApproach()
    {
        var nav = new NavigationManager();
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=3, Distance=100 }, 15);
        Game.GameTime += 2533;
        nav.Update(new NavigationInfo { Turn=3, Distance=47 }, 26);
        Game.GameTime += 1550;
        nav.Update(new NavigationInfo { Turn=3, Distance=10 }, 26);
        Expect("turn_left_100");
        nav.Update(new NavigationInfo { Turn=4, Distance=61 }, 34);
        Game.GameTime += 250;
        nav.Update(new NavigationInfo { Turn=4, Distance=52 }, 34);
        Expect("turn_right");
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=7, Distance=31 }, 29);
        Game.GameTime += 500;
        nav.Update(new NavigationInfo { Turn=7, Distance=15.8f }, 29);
        Expect("turn_right");
    }

    private static void FinalRetry()
    {
        var nav = new NavigationManager();
        nav.Reset();
        nav.Update(new NavigationInfo { Turn=4, Distance=90 }, 16);
        Expect("turn_right_100");
        Game.GameTime += 500;
        nav.Update(new NavigationInfo { Turn=4, Distance=29 }, 12);
        Expect();
        Game.GameTime += 4500;
        nav.Update(new NavigationInfo { Turn=4, Distance=16 }, 8);
        Expect("turn_right");
    }

    private static void WaypointLifecycle()
    {
        Script script = Create(new Vehicle());
        script.Step(500);
        Expect();
        World.WaypointBlip = new Blip { Position = new Vector3 { X = 10f } };
        Input(script, 3, 650f);
        Expect("calculating");
        if (GPS.DestinationX != 10f) throw new InvalidOperationException("Waypoint was not used.");

        World.WaypointBlip = null;
        script.Step(500);
        Expect("arrived");
        script.Step(500);
        Expect();
        World.WaypointBlip = new Blip();
        Input(script, 4, 100f);
        Expect("turn_right_100");
    }

    private static void Thresholds()
    {
        Vehicle sedan = new Vehicle { Speed=32 };
        Script script = Create(sedan);
        World.WaypointBlip = new Blip();
        Input(script, 3, 510f);
        Expect("calculating");
        Game.GameTime += 4000;
        Input(script, 3, 500f);
        Game.GameTime += 4000;
        Input(script, 3, 300f);
        sedan.Speed = 20;
        Game.GameTime += 4000;
        Input(script, 3, 100f);
        Input(script, 3, 100f);
        Expect("turn_left_300");
        Game.GameTime += 2000;
        sedan.Speed = 40f;
        Input(script, 3, 60f);
        Input(script, 3, 25f);
        Expect("turn_left");
    }

    private static void VehicleEligibility()
    {
        Script script = Create(new Vehicle { IsMotorcycle = true });
        World.WaypointBlip = new Blip();
        Input(script, 3, 100f);
        Expect();
        Game.Player.Character.CurrentVehicle = new Vehicle { ClassType = VehicleClass.OffRoad };
        Input(script, 3, 100f);
        Expect();
        Game.Player.Character.CurrentVehicle = new Vehicle { ClassType = VehicleClass.SUVs };
        Input(script, 3, 100f);
        Expect("turn_left_100");
        Game.Player.Character.CurrentVehicle = null;
        Input(script, 3, 100f);
        Expect();
        Game.Player.Character.CurrentVehicle = new Vehicle();
        Input(script, 3, 100f);
        Expect("turn_left_100");
    }

    private static void Mute()
    {
        Script script = Create(new Vehicle());
        World.WaypointBlip = new Blip();
        ScriptSettings.VoiceEnabled = false;
        Input(script, 3, 100f);
        Expect();
        ScriptSettings.VoiceEnabled = true;
        Input(script, 3, 100f);
        Expect("turn_left_100");
        ScriptSettings.VoiceEnabled = false;
        Input(script, 3, 20f);
        Expect();
    }

    private static void DirectionChangeAndReroute()
    {
        Script script = Create(new Vehicle());
        World.WaypointBlip = new Blip();
        Input(script, 3, 100f);
        Expect("turn_left_100");

        World.WaypointBlip.Position = new Vector3 { X = 20f };
        Input(script, 4, 100f);
        Expect("turn_right_100");
        if (GPS.DestinationX != 20f) throw new InvalidOperationException("New destination was not used.");
    }

    private static void ConsecutiveSameDirection()
    {
        Script script = Create(new Vehicle());
        World.WaypointBlip = new Blip();
        Input(script, 3, 100f);
        Game.GameTime += 4500;
        Input(script, 3, 20f);
        Expect("turn_left_100", "turn_left");
        Game.GameTime += 3000;
        Input(script, 3, 180f);
        Input(script, 3, 100f);
        Game.GameTime += 4500;
        Input(script, 3, 20f);
        Expect("turn_left_100", "turn_left");
    }

    private static void LaneDrift()
    {
        Script script = Create(new Vehicle());
        World.WaypointBlip = new Blip();
        Input(script, 4, 89f);
        Input(script, 1, 0f);
        Input(script, 8, 0f);
        Input(script, 2, 0f);
        Input(script, 4, 61f);
        Input(script, 3, 55f);
        Input(script, 4, 45f);
        Game.GameTime += 1000;
        Input(script, 4, 29f);
        Expect("turn_right_100", "turn_right");
    }

    private static void StraightLookahead()
    {
        var car = new Vehicle { Speed = 15, ClassType = VehicleClass.Super };
        Script script = Create(car);
        World.WaypointBlip = new Blip();
        Function.Available = true;
        Input(script, 2, 0);
        Input(script, 2, 0);
        Expect("turn_right_100");
        Game.GameTime += 2600;
        Input(script, 4, 28);
        Expect("turn_right");
        Function.Available = false;
    }

    private static void RecordedBends()
    {
        var a = new Vector3 { X=-158, Y=-1512.1f, Z=32.7f };
        var b = new Vector3 { X=-134.8f, Y=-1531.2f, Z=33.3f };
        var c = new Vector3 { X=-144.2f, Y=-1549.8f, Z=33.5f };
        if (Landmarks.Bend(a,b,c) != 4 || Landmarks.Bend(c,b,a) != 3) throw new Exception("Recorded right");
        c.Z += 12;
        if (Landmarks.Bend(a,b,c) != 0) throw new Exception("Overpass");
    }

    private static void AmbiguousJunction()
    {
        Function.Available = true;
        foreach (int flags in new[] {128, 64, 256})
        {
            Function.Earlier = flags;
            var script = Create(new Vehicle { Speed=16, ClassType=VehicleClass.Super });
            World.WaypointBlip = new Blip();
            Input(script, 4, 90);
            Input(script, 4, 80);
            Expect("turn_right_100");
        }
        Function.Earlier = 0;
        Function.Target = 128;
        var next = Create(new Vehicle { Speed=16, ClassType=VehicleClass.Super });
        World.WaypointBlip = new Blip();
        Input(next, 4, 85);
        Input(next, 4, 80);
        Expect("turn_right_100");
        Function.Target = 256;
        Function.Available = false;
    }

    private static void StableCorrection()
    {
        var script = Create(new Vehicle { Speed=14 });
        World.WaypointBlip = new Blip();
        for (int i=0; i<30; i++) Input(script, 8, 0);
        Expect("re_calculating");
    }

    private static void OffRoadVehicleWithGps()
    {
        var car = new Vehicle { ClassType = VehicleClass.OffRoad, Model = new Model { Hash = (int)VehicleHash.Bodhi2 } };
        Script script = Create(car);
        World.WaypointBlip = new Blip();
        Input(script, 3, 100);
        Expect("turn_left_100");
    }

    private static void VehicleTiers()
    {
        var car = new Vehicle { ClassType = VehicleClass.Sedans };
        if (Landmarks.Premium(car)) throw new Exception("ordinary sedan");
        car.Model.Hash = (int)VehicleHash.Tailgater;
        if (!Landmarks.Premium(car)) throw new Exception("Michael");
        car.Model.Hash = (int)VehicleHash.Bodhi2;
        car.ClassType = VehicleClass.OffRoad;
        Script script = Create(car);
        World.WaypointBlip = new Blip();
        Input(script, 3, 100);
        Expect("turn_left_100");
    }

    private static void TraceLimits()
    {
        if (Function.Samples != 0) throw new Exception("Tracing must default off");
        var trace = new RouteTrace();
        var car = new Vehicle();
        var info = new NavigationInfo { Turn = 3, Distance = 90f };
        var dest = new Vector3();
        Game.GameTime = 5000;
        trace.Sample(car, info, dest);
        if (Function.Samples == 0 || Function.Props != 0) throw new Exception("Unavailable route");
        int first = Function.Samples;
        Game.GameTime += 500;
        trace.Sample(car, info, dest);
        if (Function.Samples != first) throw new Exception("Throttling");
        Game.GameTime += 500;
        Function.Available = true;
        trace.Sample(car, info, dest);
        if (Function.Samples <= first || Function.Samples - first > 14 ||
            Function.Props < 1 || Function.Props > 8) throw new Exception("Sampling budget");
        int count = Function.Samples;
        info.Distance = 500f;
        Game.GameTime += 1000;
        trace.Sample(car, info, dest);
        if (Function.Samples != count) throw new Exception("Distant maneuver");
    }

    private static void SettingsAreCached()
    {
        var script = Create(new Vehicle { Speed = 12 });
        World.WaypointBlip = new Blip { Position = new Vector3 { X = 400 } };
        Input(script, 4, 100);
        Expect("turn_right_100");
        int loads = ScriptSettings.Loads;

        for (int i = 0; i < 20; i++) script.Step(250);

        Expect();
        if (ScriptSettings.Loads != loads) throw new Exception("Unchanged INI was reloaded during ticks");
    }

    private static void VehicleSwitchAndAbort()
    {
        var script = Create(new Vehicle { ClassType = VehicleClass.Super, Speed = 12 });
        World.WaypointBlip = new Blip { Position = new Vector3 { X = 400 } };
        Input(script, 4, 100);
        Expect("turn_right_100");

        AudioPlayer.Stopped = false;
        Game.Player.Character.CurrentVehicle = new Vehicle { ClassType = VehicleClass.Sedans, Speed = 12 };
        Input(script, 3, 100);
        Expect("turn_left_100");
        if (!AudioPlayer.Stopped) throw new Exception("Vehicle switch should stop the previous route");

        AudioPlayer.Stopped = false;
        script.Abort();
        Expect();
        if (!AudioPlayer.Stopped) throw new Exception("Script abort should stop speech");
    }

    private static void TraceEnabled()
    {
        var script = Create(new Vehicle { Speed = 12 });
        World.WaypointBlip = new Blip { Position = new Vector3 { X = 400 } };
        ScriptSettings.TraceEnabled = true;
        int samples = Function.Samples;
        try
        {
            Game.GameTime = 5000;
            Input(script, 4, 100);
            Expect("turn_right_100");
            if (Function.Samples <= samples) throw new Exception("TraceRoute did not sample the selected route");
        }
        finally
        {
            ScriptSettings.TraceEnabled = false;
        }
    }

    public static void Main()
    {
        foreach (Action test in new Action[] {
            TraceLimits, JunctionGeometry, SlowTraffic, RecordedBraking, MissedFinal, WaypointLifecycle, Thresholds, VehicleEligibility, Mute,
            DirectionChangeAndReroute, LaneDrift, ConsecutiveSameDirection, QuietApproach, Overrides, TightTurns, StraightBeforeTurn, FastApproach, EarlyGeometry, SharedGuidance, FinalRetry, StraightLookahead, OffRoadVehicleWithGps, VehicleTiers, RecordedBends, AmbiguousJunction, StableCorrection, SettingsAreCached, VehicleSwitchAndAbort, TraceEnabled, SharpTurns, RecordedAdvances, HighwayLookahead, AdjacentLefts })
        {
            try { test(); } catch (Exception e) { AudioPlayer.Clips.Clear(); Function.Available = false; Function.BendAt=80; Console.Error.WriteLine(test.Method.Name + ": " + e.Message); Environment.ExitCode=1; continue; }
            Console.WriteLine("PASS " + test.Method.Name);
        }
    }
}

namespace GTA.Native
{
    public enum Hash { GET_POS_ALONG_GPS_TYPE_ROUTE, GET_VEHICLE_NODE_PROPERTIES,
        GET_CLOSEST_OBJECT_OF_TYPE, GET_ENTITY_COORDS, GET_ENTITY_HEADING, GET_HASH_KEY }
    public class OutputArgument : IDisposable
    {
        public object Value;
        public T GetResult<T>() { return Value == null ? default(T) : (T)Value; }
        public void Dispose() {}
    }
    public static class Function
    {
        public static int BendAt = 80;
        public static int Samples, Props, Earlier, Target = 256;
        public static bool Available;
        public static T Call<T>(Hash hash, params object[] args)
        {
            if (hash == Hash.GET_POS_ALONG_GPS_TYPE_ROUTE)
            {
                if (!(bool)args[1] || (int)args[3] != 0) throw new Exception("Wrong GPS slot");
                Samples++;
                float x = (float)args[2];
                ((OutputArgument)args[0]).Value = new Vector3 { X = System.Math.Min(x,BendAt), Y = System.Math.Min(0,BendAt-x) };
                return (T)(object)Available;
            }
            if (hash == Hash.GET_VEHICLE_NODE_PROPERTIES)
            {
                ((OutputArgument)args[4]).Value = (float)args[0] == BendAt && (float)args[1] == 0 ? Target : (float)args[0] == 20 ? Earlier : 0;
                return (T)(object)true;
            }
            if (hash == Hash.GET_CLOSEST_OBJECT_OF_TYPE) Props++;
            return default(T);
        }
    }
}
