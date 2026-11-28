using System.Drawing;
using CalloutCore;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace LSInterceptor
{
    // A tuned exotic stolen from a dealership. The manufacturer's GPS tracker pings every 10 s until the thief
    // finds and rips it out (2.5-4 min). Visual contact starts a pursuit up to 295 km/h: lights killed at night,
    // nitrous on the straights, and if the car dies the thief carjacks a motorist, twice if he has to.
    [CalloutInfo("[Interceptor] Stolen supercar - very high-speed flight", CalloutProbability.Medium)]
    public sealed class StolenSupercar : RealCallout
    {
        private static readonly string[] Cars = { "t20", "zentorno", "osiris", "turismor", "entityxf", "adder", "reaper", "tempesta", "italigtb", "cheetah", "infernus", "vacca" };
        private static readonly string[] Thieves = { "g_m_y_mexgoon_02", "a_m_y_downtown_01", "g_m_y_famca_01", "a_m_y_stbla_02", "a_m_y_soucent_04" };
        private static readonly string[] Owners = { "Holden Tremaine", "Lacey Sorensen", "Marcus Abernathy", "Elena Vasquez-Ohl", "Rupert Kinsley" };

        private Vector3 spawnAt;
        private float spawnHeading;
        private Vehicle car;
        private Ped thief;
        private Tracker gps;
        private PursuitBrain brain;
        private bool trackerAlive = true;
        private int ripOutMs;
        private float topSpeed;
        private string plate;

        public override bool OnBeforeCalloutDisplayed()
        {
            if (!Spawn.RoadAway(Me.Position, 550f, 950f, null, out spawnAt, out spawnHeading)) return false;
            CalloutPosition = spawnAt;
            ShowCalloutAreaBlipBeforeAccepting(spawnAt, 150f);
            AddMinimumDistanceCheck(350f, spawnAt);
            CalloutMessage = "Supercar theft - vehicle fleeing";
            CalloutAdvisory = "Manufacturer GPS tracker active. Peaks above 250 km/h reported.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " WE_HAVE_0" + Rnd.Int(1, 3) + " CRIME_GRAND_THEFT_AUTO_0" + Rnd.Int(1, 5) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_03_0" + Rnd.Int(1, 3), spawnAt);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            car = Spawn.Car(Scene, Cars, spawnAt, spawnHeading);
            if (!car) return false;
            Nat.Ground(car);
            Nat.Tune(car);
            plate = CoreRules.Plate(Rnd.R);
            car.LicensePlate = plate;
            car.IsStolen = true;
            car.DirtLevel = 0f;
            Functions.SetVehicleOwnerName(car, Rnd.Pick(Owners));
            thief = Spawn.Into(Scene, car, Thieves, -1);
            if (!thief) return false;
            thief.KeepTasks = true;
            try { Functions.GetPersonaForPed(thief).Wanted = true; } catch { }
            Nat.Driver(thief, 1f, .9f);
            Nat.Wander(thief, car, 36f, Nat.StyleEscape);   // drives hard but does not know he is tracked yet
            Nat.ForwardSpeed(car, 25f);
            brain = new PursuitBrain(InterceptorRules.Profile("supercar"));
            brain.Add(thief, false);
            ripOutMs = Rnd.Int(150000, 240000);
            gps = new Tracker(Scene, "GPS tracker", Color.Orange);
            gps.Ping(car.Position, InterceptorRules.PingError(car.DistanceTo(Me)));
            gps.NextPing = Game.GameTime + InterceptorRules.PingMs;
            Radio.Notify("Stolen supercar", Radio.Describe(car) + ", plaque " + plate + ". Ripped from the dealership 6 min ago. Tracker: position every 10 s.");
            return true;
        }

        protected override void Tick()
        {
            if (!thief) { Finish("Suspect not found, vehicle reported stolen (BOLO issued)."); return; }
            Ped me = Me;
            if (!brain.Started)
            {
                Track(me);
                return;
            }
            brain.Update();
            Vehicle v = thief.IsAlive && thief.IsInAnyVehicle(false) ? thief.CurrentVehicle : null;
            if (v && v.Speed > topSpeed) topSpeed = v.Speed;
            if (!brain.AnyFree || !brain.Running) Finish(Report());
        }

        private void Track(Ped me)
        {
            float d = thief.DistanceTo(me);
            if (InterceptorRules.Visual(d, CoreRules.Night(Nat.Hours())))
            {
                gps.Clear();
                Scene.Mark(thief, Color.Red, "Stolen supercar");
                Radio.Say("~r~Visual contact~s~: " + Radio.Describe(car) + ", it is speeding up!", 4000);
                brain.Start();
                return;
            }
            if (trackerAlive && Elapsed > ripOutMs)
            {
                trackerAlive = false;
                Radio.Notify("Tracker", "Signal lost: the thief ripped out the box. Last position: " + Radio.Where(gps.Last) + ".");
                Radio.Scanner("ALL_UNITS_ATTEMPT_TO_REAQUIRE_01");
            }
            if (trackerAlive && Game.GameTime >= gps.NextPing && car)
            {
                gps.NextPing = Game.GameTime + InterceptorRules.PingMs;
                gps.Ping(car.Position, InterceptorRules.PingError(d));
            }
            if (!trackerAlive && Elapsed > ripOutMs + 240000)
                Finish("Vehicle not found after the tracker was lost. Alert issued to all units.");
        }

        private string Report()
        {
            string fate = !thief ? "suspect vanished" : (thief.IsDead ? "suspect deceased" : (Functions.IsPedArrested(thief) || thief.IsCuffed ? "suspect arrested" : "suspect on the run, search ongoing"));
            return "Supercar " + plate + " : " + fate + ". Maximum speed recorded " + CoreRules.Kmh(topSpeed) + " km/h, pursuit of " + brain.Seconds / 60 + " min " + brain.Seconds % 60 + " s.";
        }

        protected override void Cleanup()
        {
            if (brain != null) brain.Stop();
        }
    }
}
