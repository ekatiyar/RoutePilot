using System;
using System.Globalization;
using System.IO;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;

namespace NavAi
{
    internal sealed class RouteTrace
    {
        private static readonly string[] Models = {
            "prop_sign_road_01a", "prop_sign_road_01b", "prop_traffic_01a",
            "prop_traffic_01b", "prop_traffic_01d", "prop_traffic_03a", "prop_traffic_03b"
        };

        private int last = -1000;
        private int remaining = 600;
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;

        private static string Point(Vector3 p) =>
            string.Format(C, "{0:F1},{1:F1},{2:F1}", p.X, p.Y, p.Z);

        private int lastCode = -1, lastGuidance = -1, decisions = 900;

        public void Decision(NavigationInfo raw, NavigationInfo guidance, float speed, string clip)
        {
            if (decisions == 0 || (lastCode == raw.Turn && lastGuidance == guidance.Direction && clip == null)) return;
            lastCode = raw.Turn;
            lastGuidance = guidance.Direction;
            decisions--;
            try
            {
                Write(string.Format(C, "t={0} code={1} distance={2:F1} request={3} guidance={4} ahead={5:F1} speed={6:F1} corner={7}",
                    Game.GameTime, raw.Turn, raw.Distance, clip ?? "-", guidance.Direction, guidance.Distance, speed,
                    guidance.Corner.HasValue ? Point(guidance.Corner.Value) : "-"));
            }
            catch (IOException) { decisions = 0; }
            catch (UnauthorizedAccessException) { decisions = 0; }
        }

        public void Sample(Vehicle car, NavigationInfo info, Vector3 destination)
        {
            int now = Game.GameTime;
            float d = info.Distance;
            if (remaining == 0 || now - last < 1000 || !(d >= 0 && d <= 160) ||
                (info.Turn < 3 || info.Turn > 7)) return;
            last = now;
            remaining--;
            try
            {
                var line = new StringBuilder();
                line.AppendFormat(C, "t={0} turn={1} raw={2:F1} speed={3:F1} pos={4} heading={5:F1} dest={6}",
                    now, info.Turn, d, car.Speed, Point(car.Position), car.Heading, Point(destination));
                using (var pos = new OutputArgument())
                using (var density = new OutputArgument())
                using (var flags = new OutputArgument())
                {
                    // Slot zero is the player waypoint. Include samples on both sides of the turn.
                    for (int offset = -10; offset <= 2; offset++)
                    {
                        float ahead = d + offset * 15f;
                        if (ahead < 0) continue;
                        line.AppendFormat(C, " | {0:F1}=", ahead);
                        if (!Function.Call<bool>(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, pos, true, ahead, 0))
                        {
                            line.Append("missing");
                            continue;
                        }
                        var p = pos.GetResult<Vector3>();
                        line.Append(Point(p)).Append('/');
                        bool found = Function.Call<bool>(Hash.GET_VEHICLE_NODE_PROPERTIES,
                            p.X, p.Y, p.Z, density, flags);
                        line.Append(found ? flags.GetResult<int>().ToString(C) : "?");
                        if (offset == 0) AppendProps(line, p);
                    }
                }
                Write(line.ToString());
            }
            catch (Exception ex)
            {
                remaining = 0;
                try { Write("Trace disabled: " + ex.Message); } catch (IOException) {}
                catch (UnauthorizedAccessException) {}
            }
        }

        private static void AppendProps(StringBuilder line, Vector3 p)
        {
            foreach (string model in Models)
            {
                int hash = Function.Call<int>(Hash.GET_HASH_KEY, model);
                int obj = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE,
                    p.X, p.Y, p.Z, 28f, hash, false, false, false);
                if (obj == 0) continue;
                var location = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, obj, false);
                float heading = Function.Call<float>(Hash.GET_ENTITY_HEADING, obj);
                line.AppendFormat(C, " {0}@{1}/{2:F1}", model, Point(location), heading);
            }
        }

        private static void Write(string line)
        {
            File.AppendAllText(@"scripts\RoutePilot.trace.log", line + Environment.NewLine);
        }
    }
}
