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
    // DEA tip: a three-truck cartel convoy is crossing the Grand Senora with methamphetamine. A surveillance
    // aircraft at altitude reports its position every 20 s (with a 120 m error). Within 220 m the convoy splits,
    // off-road, three ways; gunmen fire from the cabs and the crew of a disabled truck fights it out in the desert.
    [CalloutInfo("[Blaine County] Cartel convoy in the desert", CalloutProbability.Medium)]
    public sealed class CartelConvoy : RealCallout
    {
        private static readonly string[] Trucks = { "mesa", "sandking", "rebel2", "bodhi2", "dubsta3", "sandking2" };
        private static readonly string[] Men = { "g_m_y_mexgoon_01", "g_m_y_mexgoon_03", "g_m_m_mexboss_01", "g_m_y_mexgang_01" };
        private static readonly string[] Guns = { "WEAPON_ASSAULTRIFLE", "WEAPON_MICROSMG", "WEAPON_COMBATMG", "WEAPON_PUMPSHOTGUN" };

        private Vector3 start, goal; private float heading;
        private readonly List<Vehicle> trucks = new List<Vehicle>();
        private readonly List<Ped> drivers = new List<Ped>();
        private readonly List<Ped> men = new List<Ped>();
        private Tracker plane;
        private PursuitBrain brain;
        private RelationshipGroup gang;
        private int kilos;

        public override bool OnBeforeCalloutDisplayed()
        {
            Ped me = Me;
            if (!BlaineRules.InCounty(me.Position.Y)) return false;
            if (!Spawn.RoadAway(me.Position, 900f, 1600f, null, out start, out heading)) return false;
            CalloutPosition = start;
            ShowCalloutAreaBlipBeforeAccepting(start, 250f);
            AddMinimumDistanceCheck(500f, start);
            CalloutMessage = "DEA intelligence - cartel convoy approaching";
            CalloutAdvisory = "3 pickups, 8 to 9 suspects with automatic weapons. Surveillance aircraft on the scene.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " WE_HAVE_0" + Rnd.Int(1, 3) + " CRIME_BRANDISHING_WEAPON_0" + Rnd.Int(1, 4) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_03_0" + Rnd.Int(1, 3), start);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            gang = new RelationshipGroup("CARTEL_CONVOY");
            Game.SetRelationshipBetweenRelationshipGroups(gang, RelationshipGroup.Cop, (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups(RelationshipGroup.Cop, gang, (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups(gang, "PLAYER", (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups("PLAYER", gang, (Relationship)5);
            brain = new PursuitBrain(BlaineRules.Profile("cartel"));
            Vector3 back = MathHelper.ConvertHeadingToDirection(heading) * -16f;
            Vector3 far; float h;
            goal = Spawn.RoadAway(start, 1800f, 2600f, null, out far, out h) ? far : start + MathHelper.ConvertHeadingToDirection(heading) * 2000f;
            kilos = Rnd.Int(30, 121);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = World.GetNextPositionOnStreet(start + back * i);
                Vehicle v = Spawn.Car(Scene, Trucks, p, heading);
                if (!v) continue;
                Nat.Ground(v);
                v.DirtLevel = 15f;
                trucks.Add(v);
                Ped d = Member(v, -1, false);
                if (!d) continue;
                drivers.Add(d);
                Member(v, 0, true);
                if (i == 0 || Rnd.Chance(.5)) Member(v, 1, true);
                d.Tasks.DriveToPosition(goal, 26f, (VehicleDrivingFlags)Nat.StyleOffroad, 25f);
                Nat.ForwardSpeed(v, 15f);
            }
            if (drivers.Count < 2) return false;
            plane = new Tracker(Scene, "Convoy (surveillance aircraft)", Color.Orange);
            plane.Ping(trucks[0].Position, 120f);
            plane.NextPing = Game.GameTime + 20000;
            Radio.Notify("DEA", "Convoy of " + trucks.Count + " vehicles: " + Radio.Describe(trucks[0]) + " in the lead. Estimated cargo: " + kilos + " kg. Do not engage alone.");
            return true;
        }

        private Ped Member(Vehicle v, int seat, bool shooter)
        {
            Ped p = Spawn.Into(Scene, v, Men, seat);
            if (!p) return null;
            p.RelationshipGroup = gang;
            p.Armor = 60; p.Accuracy = 18; p.KeepTasks = true;
            p.Inventory.GiveNewWeapon(Rnd.Pick(Guns), 800, true);
            Nat.Combat(p, 2, 2, 2);
            try { Functions.AddPedContraband(p, ContrabandType.Narcotics, "Packaged methamphetamine (1 kg)"); } catch { }
            brain.Add(p, shooter);
            men.Add(p);
            return p;
        }

        protected override void Tick()
        {
            Ped me = Me;
            if (!brain.Started)
            {
                foreach (Vehicle v in trucks)
                {
                    if (!v || !BlaineRules.Split(v.DistanceTo(me))) continue;
                    Split();
                    return;
                }
                if (Game.GameTime >= plane.NextPing && trucks[0])
                {
                    plane.NextPing = Game.GameTime + 20000;
                    plane.Ping(trucks[0].Position, 120f);
                    Radio.Notify("Surveillance aircraft", "Convoy on " + Radio.Where(trucks[0].Position) + ", heading " + CoreRules.CompassFr(trucks[0].Heading) + ", " + CoreRules.Kmh(trucks[0].Speed) + " km/h.");
                }
                if (trucks[0] && trucks[0].DistanceTo(goal) < 40f) Finish("The convoy reached its delivery point before the interception. File handed to the DEA.");
                return;
            }
            brain.Update();
            if (!brain.AnyFree || !brain.Running) Finish(Report());
        }

        // Three ways at once, cross-country, gunmen opening up from the cabs.
        private void Split()
        {
            plane.Clear();
            foreach (Vehicle v in trucks) if (v) Scene.Mark(v, Color.Red, "Cartel vehicle");
            brain.Start();
            try { Functions.RequestBackup(Me.Position, EBackupResponseType.Pursuit, EBackupUnitType.StateUnit); } catch { }
            Radio.Say("~r~The convoy splits in three and opens fire!", 5000);
            Radio.Scanner("OFFICERS_REPORT_0" + Rnd.Int(1, 4) + " CRIME_SHOTS_FIRED_AT_AN_OFFICER_0" + Rnd.Int(1, 4) + " UNITS_RESPOND_CODE_99_0" + Rnd.Int(1, 4));
        }

        private string Report()
        {
            int caught = brain.Count(p => Functions.IsPedArrested(p) || p.IsCuffed);
            int dead = brain.Count(p => p.IsDead);
            int seized = 0;
            foreach (Vehicle v in trucks) if (v && Me.DistanceTo(v) < 400f) seized++;
            return "Cartel convoy: " + caught + " interpelle(s), " + dead + " neutralized on " + men.Count + ". Vehicles seized: " + seized + "/" + trucks.Count
                + " (" + (kilos * seized / System.Math.Max(1, trucks.Count)) + " kg of methamphetamine). Handed to the DEA.";
        }

        protected override void Cleanup()
        {
            if (brain != null) brain.Stop();
        }
    }
}
