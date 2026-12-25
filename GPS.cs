using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace NavAi
{
    public class GPS
    {
        public GPS()
        {
        }

        public NavigationInfo GetTurn(Vector3 dest)
        {
            try
            {
                using (OutputArgument direction = new OutputArgument())
                using (OutputArgument unk = new OutputArgument())
                using (OutputArgument distance = new OutputArgument())
                {
                    int result = Function.Call<int>(
                        (Hash)0xF90125F1F79ECDF8,
                        dest.X,
                        dest.Y,
                        dest.Z,
                        false,
                        direction,
                        unk,
                        distance
                    );

                    int turn = direction.GetResult<int>();
                    float dist = distance.GetResult<float>();

                    if (turn < 1 || turn > 8 || !(dist >= 0 && dist <= 30000)) return null;

                    NavigationInfo info = new NavigationInfo();

                    info.Turn = turn;
                    info.Distance = dist;

                    return info;
                }
            }
            catch (Exception ex)
            {
                Diagnostics.Report("route", ex);
                return null;
            }
        }
    }
}