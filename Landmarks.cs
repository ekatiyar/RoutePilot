using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace NavAi
{
    internal sealed class Landmarks
    {
        const int Junction = 128, Light = 256, Highway = 64;
        readonly Vector3[] points = new Vector3[34];
        readonly int[] flags = new int[34];
        int previousTurn, previousTime;
        Vector3 previousPoint;

        internal static bool Premium(Vehicle car)
        {
            switch ((VehicleHash)car.Model.Hash)
            {
                case VehicleHash.Buffalo2:
                case VehicleHash.Tailgater: return true;
                case VehicleHash.Bodhi2:
                case VehicleHash.Sultan:
                case VehicleHash.Primo:
                case VehicleHash.Emperor:
                case VehicleHash.Emperor2: return false;
            }
            return car.ClassType == VehicleClass.Super || car.ClassType == VehicleClass.Sports ||
                   car.ClassType == VehicleClass.Coupes;
        }

        internal bool Pending => previousTurn != 0 && previousTime == Game.GameTime;
        internal void Reset() => previousTurn = 0;

        internal static int Bend(Vector3 a, Vector3 b, Vector3 c)
        {
            double x = b.X-a.X, y = b.Y-a.Y, u = c.X-b.X, v = c.Y-b.Y;
            if (x*x+y*y < 100 || u*u+v*v < 100 || Math.Abs(a.Z-c.Z) > 6) return 0;
            double angle = Math.Atan2(x*v-y*u, x*u+y*v) * 180 / Math.PI;
            if (Math.Abs(angle) < 52 || Math.Abs(angle) > 125) return 0;
            return angle > 0 ? 3 : 4;
        }

        internal static bool Close(Vector3 a, Vector3 b) =>
            Math.Abs(a.Z-b.Z) < 4 && (a.X-b.X)*(a.X-b.X)+(a.Y-b.Y)*(a.Y-b.Y) < 400;

        internal static Vector3? Corner(Vehicle car, NavigationInfo info)
        {
            float d = info.Distance;
            if (info.Direction != 3 && info.Direction != 4 || d < 12 || d > 340) return null;
            using (var pos = new OutputArgument())
            {
                if (!Function.Call<bool>(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, pos, true, d, 0)) return null;
                var b = pos.GetResult<Vector3>();
                var origin = car.Position;
                float x = b.X-origin.X, y = b.Y-origin.Y;
                if (x*x+y*y > (d+12)*(d+12)) return null;
                if (!Function.Call<bool>(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, pos, true, Math.Max(0,d-15), 0)) return null;
                var a = pos.GetResult<Vector3>();
                if (!Function.Call<bool>(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, pos, true, d+15, 0)) return null;
                var c = pos.GetResult<Vector3>();
                if (!Close(a,b) || !Close(b,c) || Bend(a,b,c) != info.Direction) return null;
                return b;
            }
        }

        internal NavigationInfo Ahead(Vehicle car, NavigationInfo raw)
        {
            if (car.Speed < 2 || raw.Turn < 2 || raw.Turn > 7) return null;
            if (raw.Turn == 3 || raw.Turn == 4) return null;
            bool highway = false;
            using (var pos = new OutputArgument())
            using (var density = new OutputArgument())
            using (var bits = new OutputArgument())
            {
                for (int i = 0; i < points.Length; i++)
                {
                    if (!Function.Call<bool>(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, pos, true, i*10f, 0)) return null;
                    var p = points[i] = pos.GetResult<Vector3>();
                    if (i == 0 && !Close(p, car.Position)) return null;
                    if (i > 0 && !Close(p, points[i-1])) return null;
                    if (!Function.Call<bool>(Hash.GET_VEHICLE_NODE_PROPERTIES, p.X,p.Y,p.Z,density,bits)) return null;
                    flags[i] = bits.GetResult<int>();
                    highway |= (flags[i] & Highway) != 0;
                    if (i < 4) continue;
                    int k = i-2;
                    int turn = Bend(points[k-2], points[k], p);
                    if (turn == 0) continue;
                    int nearby = flags[k-1] | flags[k] | flags[k+1];
                    bool ambiguous = raw.Turn == 6 || raw.Turn == 7;
                    if (ambiguous && Math.Abs(raw.Distance-k*10) > 20) return null;
                    if (k < (ambiguous ? 3 : 4) || (nearby & (Junction|Light)) == 0) return null;
                    if (highway && (nearby & Junction) == 0) return null;
                    bool stable = previousTurn == turn && Game.GameTime-previousTime < 900 &&
                                  Close(previousPoint, points[k]);
                    previousTurn = turn;
                    previousTime = Game.GameTime;
                    previousPoint = points[k];
                    if (!stable) return null;
                    return new NavigationInfo { Turn=turn, Corner=points[k], Distance=k*10 };
                }
            }
            return null;
        }
    }
}
