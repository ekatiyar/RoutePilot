using System;
using GTA;
using GTA.Math;

namespace NavAi
{
    public class Main : Script
    {
        private bool hasNavigationStarted = false;

        private Vehicle currentVehicle = null;
        private bool vehicleHasGPS = false;

        private readonly GPS gps = new GPS();
        private readonly NavigationManager navigationManager = new NavigationManager();

        private readonly Menu menu = new Menu();

        private readonly RouteTrace trace = new RouteTrace();
        private readonly Landmarks landmarks = new Landmarks();
        private Vector3 destination;
        private int lastNavigationUpdate;

        public Main()
        {
            Tick += OnTick;
            Aborted += delegate { EndRoute(); };
            Interval = 0;
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                menu.Process();
                int now = Game.GameTime;
                if (unchecked((uint)(now - lastNavigationUpdate)) < 250) return;
                lastNavigationUpdate = now;
                NavigationSettings.Refresh(now);
                Ped player = Game.Player.Character;
                Vehicle vehicle = player.IsInVehicle() ? player.CurrentVehicle : null;
                if (currentVehicle != vehicle)
                {
                    EndRoute();
                    currentVehicle = vehicle;
                    vehicleHasGPS = vehicle != null && !vehicle.IsAircraft && !vehicle.IsBicycle &&
                        !vehicle.IsMotorcycle && !vehicle.IsBoat && DoesVehicleHaveGPS(vehicle);
                }
                if (!vehicleHasGPS) return;

                var settings = NavigationSettings.Current;
                if (!settings.GetValue("Navigation", "VoiceAnnouncements", true))
                {
                    EndRoute();
                    return;
                }

                string tier = settings.GetValue("Navigation", "Tier", "Automatic");
                bool premium = tier == "Premium" || (tier != "Basic" && Landmarks.Premium(vehicle));
                navigationManager.Basic = !premium;
                Blip waypoint = World.WaypointBlip;
                if (waypoint == null || !waypoint.Exists())
                {
                    if (hasNavigationStarted)
                    {
                        var pos = vehicle.Position;
                        float x = pos.X - destination.X, y = pos.Y - destination.Y;
                        EndRoute();
                        if (x*x + y*y <= 40*40) navigationManager.PlayArrived();
                    }
                    return;
                }

                bool starting = !hasNavigationStarted;
                if (starting || !Landmarks.Close(destination, waypoint.Position))
                {
                    EndRoute();
                    destination = waypoint.Position;
                    hasNavigationStarted = true;
                }

                NavigationInfo navigationInfo = gps.GetTurn(waypoint.Position);
                if (navigationInfo == null) return;

                float speed = vehicle.Speed;

                string timing = settings.GetValue("Navigation", "Timing", "Early");
                float lead = timing == "Standard" ? 2.5f : timing == "Earlier" ? 4.25f : 3.35f;
                NavigationInfo cue = null;
                if (navigationInfo.Distance <= 340 || navigationInfo.Turn == 2)
                {
                    try
                    {
                        cue = landmarks.Ahead(vehicle, navigationInfo);
                        if (cue == null) navigationInfo.Corner = Landmarks.Corner(vehicle, navigationInfo);
                    }
                    catch (Exception ex) { landmarks.Reset(); Diagnostics.Report("landmark", ex); }
                }
                bool waiting = cue == null && landmarks.Pending &&
                    (navigationInfo.Turn == 6 || navigationInfo.Turn == 7 || navigationInfo.Distance > speed * (lead + 0.25f));
                if (starting && !waiting && cue == null && navigationInfo.Distance > 500)
                    navigationManager.PlayCalculating();
                if (!waiting)
                    navigationManager.Update(cue ?? navigationInfo, speed, lead);
                if (settings.GetValue("Navigation", "TraceRoute", false))
                {
                    trace.Decision(navigationInfo, cue ?? navigationInfo, speed, waiting ? "pending" : navigationManager.LastClip);
                    trace.Sample(vehicle, navigationInfo, waypoint.Position);
                }
            }
            catch (Exception ex)
            {
                if (Diagnostics.Report("navigation", ex))
                    GTA.UI.Screen.ShowSubtitle("RoutePilot interrupted. See RoutePilot.errors.log.", 3500);
            }
        }

        private void EndRoute()
        {
            hasNavigationStarted = false;
            landmarks.Reset();
            navigationManager.Reset();
        }

        private bool DoesVehicleHaveGPS(Vehicle vehicle)
        {
            if ((VehicleHash)vehicle.Model.Hash == VehicleHash.Bodhi2) return true;
            switch (vehicle.ClassType)
            {
                case VehicleClass.Compacts:
                case VehicleClass.Muscle:
                case VehicleClass.Sedans:
                case VehicleClass.Coupes:
                case VehicleClass.SUVs:
                case VehicleClass.Sports:
                case VehicleClass.Super:
                case VehicleClass.SportsClassics:
                    return true;

                default:
                    return false;
            }
        }
    }
}