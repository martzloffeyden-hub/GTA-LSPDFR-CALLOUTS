using System.Collections.Generic;
using System.Drawing;
using CalloutCore;
using LSPD_First_Response;
using LSPD_First_Response.Engine.Scripting.Entities;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace BlaineCountyOps
{
    // Fort Zancudo's radar picks up a light aircraft flying under 150 m with no flight plan. It drops bales over
    // the county to a ground crew (pickup + dirt bike). The crew collects the load and runs cross-country;
    // catch them at the drop and the bales on the ground are evidence. The plane keeps going and is handed off.
    [CalloutInfo("[Blaine County] Aerial contraband drop", CalloutProbability.Medium)]
    public sealed class SmugglerPlane : RealCallout
    {
        private static readonly string[] Planes = { "cuban800", "duster", "velum", "mammatus" };
        private static readonly string[] Pickups = { "bison", "sadler", "rebel2", "bobcatxl" };
        private static readonly string[] Bikes = { "sanchez", "sanchez2", "manchez" };
        private static readonly string[] Crew = { "g_m_y_mexgoon_02", "a_m_m_hillbilly_02", "g_m_m_chicold_01", "a_m_y_methhead_01" };
        private static readonly string[] Bales = { "prop_box_wood02a", "prop_box_wood05a", "prop_mb_cargo_02a" };

        private Vector3 drop, planeStart, exit;
        private Vehicle plane, pickup, bike;
        private Ped pilot, rider;
        private readonly List<Ped> crew = new List<Ped>();
        private readonly List<Rage.Object> bales = new List<Rage.Object>();
        private Tracker radar;
        private PursuitBrain brain;
        private int phase;   // 0 inbound, 1 dropped, 2 crew fleeing
        private int collected, kilosPerBale;
        private uint nextCrewTask, handoffAt;

        public override bool OnBeforeCalloutDisplayed()
        {
            Ped me = Me;
            if (!BlaineRules.InCounty(me.Position.Y)) return false;
            Vector3 road; float h;
            if (!Spawn.RoadAway(me.Position, 900f, 1500f, null, out road, out h)) return false;
            drop = Spawn.OnGround(road.Around2D(50f, 80f));
            CalloutPosition = drop;
            ShowCalloutAreaBlipBeforeAccepting(drop, 400f);
            AddMinimumDistanceCheck(600f, drop);
            CalloutMessage = "Suspicious low-flying aircraft - probable drop";
            CalloutAdvisory = "Fort Zancudo radar: single-engine plane without a flight plan, transponder off, 120 m above ground.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " WE_HAVE_0" + Rnd.Int(1, 3) + " CRIME_10_99_DAVID_01 IN_OR_ON_POSITION UNITS_RESPOND_CODE_02_0" + Rnd.Int(1, 3), drop);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            Vector3 dir = MathHelper.ConvertHeadingToDirection(Rnd.Range(0f, 360f));
            planeStart = drop - dir * 2600f + new Vector3(0f, 0f, 260f);
            exit = drop + dir * 6000f + new Vector3(0f, 0f, 200f);
            plane = Spawn.Car(Scene, Planes, planeStart, Spawn.HeadingTo(planeStart, drop));
            if (!plane) return false;
            plane.IsEngineOn = true;
            pilot = Spawn.Into(Scene, plane, Crew, -1);
            if (!pilot) return false;
            Nat.ForwardSpeed(plane, 55f);
            Nat.Plane(pilot, plane, drop + new Vector3(0f, 0f, 120f), 55f, 90f);

            Vector3 road; float h;
            Spawn.Road(drop, out road, out h);
            pickup = Spawn.Car(Scene, Pickups, road, h);
            bike = Spawn.Car(Scene, Bikes, Spawn.OnGround(road.Around2D(6f)), h);
            brain = new PursuitBrain(BlaineRules.Profile("smuggler"));
            for (int i = 0; i < 3; i++)
            {
                Ped p = Spawn.Person(Scene, Crew, Spawn.OnGround(drop.Around2D(4f, 12f)), Rnd.Range(0f, 360f));
                if (!p) continue;
                p.KeepTasks = true;
                p.Inventory.GiveNewWeapon(i == 0 ? "WEAPON_ASSAULTRIFLE" : "WEAPON_PISTOL", 300, true);
                Nat.Combat(p, 1, 1, 1);
                Nat.Scenario(p, i == 0 ? "WORLD_HUMAN_GUARD_STAND" : "WORLD_HUMAN_SMOKING");
                try { Functions.AddPedContraband(p, ContrabandType.Narcotics, "Cocaine residue on the gloves"); } catch { }
                crew.Add(p);
            }
            if (crew.Count == 0) return false;
            kilosPerBale = Rnd.Int(18, 31);
            radar = new Tracker(Scene, "Aeronef (radar)", Color.Purple);
            radar.Ping(plane.Position, 300f);
            radar.NextPing = Game.GameTime + 15000;
            Radio.Notify("Military radar", "Contact at " + (int)plane.DistanceTo(Me) + " m, heading " + CoreRules.CompassFr(plane.Heading) + ". Probable drop zone in yellow.");
            Scene.Area(drop, 250f, Color.Yellow, "Probable drop zone");
            return true;
        }

        protected override void Tick()
        {
            Ped me = Me;
            if (phase == 0) Inbound(me);
            else if (phase == 1) Collect(me);
            else
            {
                brain.Update();
                if (!brain.AnyFree || !brain.Running) Finish(Report());
            }
            if (handoffAt != 0 && Game.GameTime > handoffAt && plane)
            {
                handoffAt = 0;
                radar.Clear();
                Radio.Notify("Aircraft", "Plane " + Radio.Describe(plane) + " tracked by Air 1 and handed to the FAA and the DEA.");
                plane.Dismiss();
            }
        }

        private void Inbound(Ped me)
        {
            if (!plane || !Alive(pilot)) { phase = 1; return; }
            if (Game.GameTime >= radar.NextPing) { radar.NextPing = Game.GameTime + 15000; radar.Ping(plane.Position, 300f); }
            Vector3 flat = new Vector3(plane.Position.X, plane.Position.Y, drop.Z);
            if (!BlaineRules.DropNow(flat.DistanceTo2D(drop))) return;
            for (int i = 0; i < 4; i++)
            {
                Rage.Object b = Scene.Prop(Bales, plane.Position + new Vector3(0f, 0f, -6f - i * 2f), 0f);
                if (!b) continue;
                b.Velocity = plane.ForwardVector * 18f + new Vector3(Rnd.Range(-2f, 2f), Rnd.Range(-2f, 2f), -4f);
                bales.Add(b);
            }
            Nat.Plane(pilot, plane, exit, 60f, 150f);
            handoffAt = Game.GameTime + 60000;
            phase = 1;
            Radio.Say("~o~Drop in progress~s~: packages are falling from the plane!", 5000);
        }

        // The crew walks to each bale, loads it (3 s), then everybody leaves cross-country.
        private void Collect(Ped me)
        {
            bool spotted = false;
            foreach (Ped p in crew) if (Alive(p) && p.DistanceTo(me) < 180f) spotted = true;
            if (spotted || collected >= bales.Count || Elapsed > 900000) { Flee(spotted); return; }
            if (Game.GameTime < nextCrewTask) return;
            nextCrewTask = Game.GameTime + 3000;
            for (int i = 0; i < crew.Count; i++)
            {
                Ped p = crew[i];
                if (!Alive(p)) continue;
                Rage.Object target = null;
                foreach (Rage.Object b in bales) if (b && (target == null || p.DistanceTo(b) < p.DistanceTo(target))) target = b;
                if (target == null) break;
                if (p.DistanceTo(target) < 2.5f) { target.Delete(); collected++; continue; }
                p.Tasks.FollowNavigationMeshToPosition(target.Position, 0f, 2f, 1.5f);
            }
        }

        private void Flee(bool spotted)
        {
            phase = 2;
            List<Ped> runners = new List<Ped>();
            int seat = -1;
            foreach (Ped p in crew)
            {
                if (!Alive(p)) continue;
                if (pickup && (seat <= 0 || !bike)) { p.Tasks.ClearImmediately(); p.WarpIntoVehicle(pickup, seat); seat++; }
                else if (bike && rider == null) { p.Tasks.ClearImmediately(); p.WarpIntoVehicle(bike, -1); rider = p; }
                runners.Add(p);
            }
            foreach (Ped p in runners) brain.Add(p, p != rider && pickup && p.IsInVehicle(pickup, false) && pickup.Driver != p);
            brain.Start();
            if (pickup) Scene.Mark(pickup, Color.Red, "Smugglers' pickup");
            if (bike) Scene.Mark(bike, Color.Red, "Smugglers' motorbike");
            Radio.Say(spotted ? "~r~The smugglers saw you and are fleeing across the fields!" : "~o~The smugglers are leaving with the goods.", 5000);
        }

        private string Report()
        {
            int caught = brain.Count(p => Functions.IsPedArrested(p) || p.IsCuffed);
            int dead = brain.Count(p => p.IsDead);
            int left = 0;
            foreach (Rage.Object b in bales) if (b) left++;
            return "Largage : " + caught + " smuggler(s) arrested, " + dead + " neutralized. Packages seized on the ground: " + left + " (" + left * kilosPerBale + " kg), carried away: " + collected
                + ". Aircraft handed to the FAA.";
        }

        protected override void Cleanup()
        {
            if (brain != null) brain.Stop();
        }
    }
}
