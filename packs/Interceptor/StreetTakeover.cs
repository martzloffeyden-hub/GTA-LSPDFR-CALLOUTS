using System.Collections.Generic;
using System.Drawing;
using CalloutCore;
using LSPD_First_Response.Engine.Scripting.Entities;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace LSInterceptor
{
    // A street takeover: four tuned cars run drag races and burnouts on a long road while a crowd films.
    // The crew keeps racing until a unit shows up lit (or anyone gets too close), then scatters:
    // spectators run, every driver flees in his own direction and the pursuit has four targets.
    [CalloutInfo("[Interceptor] Street takeover - illegal street race", CalloutProbability.Medium)]
    public sealed class StreetTakeover : RealCallout
    {
        private static readonly string[] Racers = { "elegy2", "jester", "sultan", "kuruma", "banshee", "comet2", "buffalo2", "dominator", "futo", "penumbra", "feltzer2", "carbonizzare" };
        private static readonly string[] Drivers = { "a_m_y_stlat_01", "a_m_y_ktown_01", "a_m_y_mexthug_01", "g_m_y_korean_01", "a_m_y_latino_01", "a_m_y_soucent_02" };
        private static readonly string[] Crowd = { "a_m_y_hipster_01", "a_f_y_hipster_02", "a_m_y_stbla_01", "a_f_y_soucent_02", "a_m_y_beach_02", "a_f_y_genhot_01" };
        private static readonly string[] CrowdActs = { "WORLD_HUMAN_CHEERING", "WORLD_HUMAN_MOBILE_FILM_SHOCKING", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_DRINKING" };

        private sealed class Racer { public Vehicle Car; public Ped Driver; public bool ToFar; }

        private Vector3 at, far;
        private float heading;
        private readonly List<Racer> racers = new List<Racer>();
        private readonly List<Ped> crowd = new List<Ped>();
        private PursuitBrain brain;
        private Blip areaBlip;
        private uint nextShow;

        public override bool OnBeforeCalloutDisplayed()
        {
            if (!Spawn.RoadAway(Me.Position, 450f, 850f, s => s.Contains("Ave") || s.Contains("Blvd") || s.Contains("Hwy") || s.Contains("Fwy") || s.Contains("Pkwy"), out at, out heading)
                && !Spawn.RoadAway(Me.Position, 450f, 850f, null, out at, out heading)) return false;
            CalloutPosition = at;
            ShowCalloutAreaBlipBeforeAccepting(at, 120f);
            AddMinimumDistanceCheck(300f, at);
            CalloutMessage = "Street takeover - street race and gathering";
            CalloutAdvisory = "About twenty witnesses. Several modified vehicles. A discreet approach is recommended.";
            Radio.Scanner("CITIZENS_REPORT_0" + Rnd.Int(1, 5) + " CRIME_DISTURBING_THE_PEACE_0" + Rnd.Int(1, 3) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_02_0" + Rnd.Int(1, 3), at);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            Vector3 fwd = MathHelper.ConvertHeadingToDirection(heading);
            Vector3 right = new Vector3(fwd.Y, -fwd.X, 0f);
            far = World.GetNextPositionOnStreet(at + fwd * 320f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = at - fwd * (11f * i) + right * (i % 2 == 0 ? -2.4f : 2.4f);
                Vehicle v = Spawn.Car(Scene, Racers, p, heading);
                if (!v) continue;
                Nat.Ground(v);
                Nat.Tune(v);
                v.LicensePlate = Rnd.Chance(.3) ? "" : CoreRules.Plate(Rnd.R);   // some run without plates
                Ped d = Spawn.Into(Scene, v, Drivers, -1);
                if (!d) continue;
                d.KeepTasks = true;
                Nat.Driver(d, .95f, 1f);
                try { Functions.AddPedContraband(d, ContrabandType.Misc, "Nitrous oxide bottle"); } catch { }
                racers.Add(new Racer { Car = v, Driver = d, ToFar = i % 2 == 0 });
            }
            if (racers.Count < 2) return false;
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 p = Spawn.OnGround(at + right * (side * Rnd.Range(9f, 13f)) + fwd * Rnd.Range(-25f, 15f));
                Ped c = Spawn.Person(Scene, Crowd, p, heading + side * 90f);
                if (!c) continue;
                Nat.Scenario(c, Rnd.Pick(CrowdActs));
                crowd.Add(c);
            }
            areaBlip = Scene.Area(at, 90f, Color.Yellow, "Street takeover");
            if (areaBlip) areaBlip.IsRouteEnabled = true;
            brain = new PursuitBrain(InterceptorRules.Profile("racer"));
            nextShow = Game.GameTime + 3000;
            return true;
        }

        protected override void Tick()
        {
            Ped me = Me;
            if (!brain.Started)
            {
                Show();
                Vehicle mine = me.IsInAnyVehicle(false) ? me.CurrentVehicle : null;
                bool lit = mine && mine.IsSirenOn;
                if (InterceptorRules.Scatter(me.DistanceTo(at), lit)) Scatter(me);
                return;
            }
            brain.Update();
            if (!brain.AnyFree || !brain.Running) Finish(Report());
        }

        // Drag races down the road and back, burnouts at the start line.
        private void Show()
        {
            if (Game.GameTime < nextShow) return;
            nextShow = Game.GameTime + 1500;
            foreach (Racer r in racers)
            {
                if (!r.Car || !Alive(r.Driver) || !r.Driver.IsInAnyVehicle(false)) continue;
                Vector3 target = r.ToFar ? far : at;
                if (r.Car.DistanceTo(target) < 25f)
                {
                    r.ToFar = !r.ToFar;
                    Nat.Burnout(r.Car, true);
                    Nat.Horn(r.Car, 800);
                    Vehicle car = r.Car; Ped drv = r.Driver; Vector3 next = r.ToFar ? far : at;
                    GameFiber.StartNew(delegate
                    {
                        GameFiber.Sleep(2500);
                        if (!car || !drv) return;
                        Nat.Burnout(car, false);
                        drv.Tasks.DriveToPosition(next, 45f, (VehicleDrivingFlags)Nat.StyleEscape, 15f);
                    }, "TakeoverLaunch");
                }
                else if (r.Car.Speed < 1f && Rnd.Chance(.25)) r.Driver.Tasks.DriveToPosition(target, 45f, (VehicleDrivingFlags)Nat.StyleEscape, 15f);
            }
        }

        private void Scatter(Ped me)
        {
            if (areaBlip) Scene.Unblip(areaBlip);
            foreach (Ped c in crowd) if (Alive(c)) c.Tasks.ReactAndFlee(me);
            List<Ped> drivers = new List<Ped>();
            foreach (Racer r in racers)
            {
                if (!Alive(r.Driver)) continue;
                if (r.Car) Nat.Burnout(r.Car, false);
                drivers.Add(r.Driver);
                Scene.Mark(r.Driver, Color.Red, "Driver fleeing");
            }
            brain.Start(drivers);
            Radio.Say("~r~They are scattering!~s~ " + drivers.Count + " vehicles are leaving in all directions.", 5000);
            Radio.Scanner("OFFICERS_REPORT_0" + Rnd.Int(1, 4) + " CRIME_RESIST_ARREST_0" + Rnd.Int(1, 5) + " IN_OR_ON_POSITION", at);
        }

        private string Report()
        {
            int caught = brain.Count(p => Functions.IsPedArrested(p) || p.IsCuffed);
            int dead = brain.Count(p => p.IsDead);
            int free = racers.Count - caught - dead;
            return "Street takeover: " + caught + " driver(s) arrested, " + dead + " decede(s), " + (free < 0 ? 0 : free) + " fleeing. Vehicles seized for impound and examination.";
        }

        protected override void Cleanup()
        {
            if (brain != null) brain.Stop();
        }
    }
}
