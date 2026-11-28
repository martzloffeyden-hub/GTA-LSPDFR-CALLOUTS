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
    // Three inmates over the wall of Bolingbroke. Nobody knows where they are: each has a search circle that
    // grows while the trail goes cold and shrinks with every lead - residents calling the tip line, people you
    // question (Y next to a civilian), the air unit's thermal camera at night, a farm truck reported stolen.
    // Fugitives move crouched from cover to cover; once seen they run, steal what they can and keep running.
    [CalloutInfo("[Blaine County] Bolingbroke escape - manhunt", CalloutProbability.Low)]
    public sealed class PrisonBreak : RealCallout
    {
        private static readonly Vector3 Prison = new Vector3(1845f, 2585f, 45.7f);
        private static readonly string[] Inmates = { "s_m_y_prisoner_01", "s_m_y_prismuscl_01" };
        private static readonly string[] FarmTrucks = { "bison", "sadler", "rebel", "bobcatxl", "rancherxl" };
        private static readonly string[] Names = { "Dale Hoskins", "Ricky Molina", "Travis Puckett", "Lionel Ward", "Earl Benavides" };

        private sealed class Fugitive
        {
            public Ped Ped; public string Name;
            public float Cx, Cy, Radius = 450f;
            public Blip Area; public Vector3 Hideout; public Vehicle Truck;
            public bool Seen, Armed, StoleTruck;
            public uint NextTask;
        }

        private readonly List<Fugitive> fugitives = new List<Fugitive>();
        private PursuitBrain brain;
        private uint lastTick, nextTip, nextThermal, nextBlip;
        private bool alarmOn;

        public override bool OnBeforeCalloutDisplayed()
        {
            Ped me = Me;
            if (!BlaineRules.InCounty(me.Position.Y) || me.DistanceTo(Prison) > 4500f) return false;
            CalloutPosition = Prison;
            ShowCalloutAreaBlipBeforeAccepting(Prison, 300f);
            AddMinimumDistanceCheck(250f, Prison);
            CalloutMessage = "Escape from Bolingbroke penitentiary";
            CalloutAdvisory = "3 inmates escaped 25 min ago. Orange clothing. One of the three convicted of homicide.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " WE_HAVE_0" + Rnd.Int(1, 3) + " CRIME_SUSPECT_ON_THE_RUN_0" + Rnd.Int(1, 4) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_03_0" + Rnd.Int(1, 3), Prison);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            brain = new PursuitBrain(BlaineRules.Profile("inmate"));
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = Spawn.OnGround(Prison.Around2D(450f, 900f));
                Ped ped = Spawn.Person(Scene, Inmates, p, Rnd.Range(0f, 360f));
                if (!ped) continue;
                ped.KeepTasks = true;
                Fugitive f = new Fugitive { Ped = ped, Name = Names[(i + Rnd.Int(0, 5)) % Names.Length] };
                try
                {
                    string[] n = f.Name.Split(' ');
                    Persona persona = new Persona(n[0], n[1], Gender.Male);
                    persona.Wanted = true;
                    Functions.SetPersonaForPed(ped, persona);
                } catch { }
                f.Cx = p.X + Rnd.Range(-200f, 200f); f.Cy = p.Y + Rnd.Range(-200f, 200f);
                NextHideout(f);
                Vector3 tp; float th;
                if (Spawn.RoadAway(f.Hideout, 20f, 120f, null, out tp, out th)) { f.Truck = Spawn.Car(Scene, FarmTrucks, tp, th); if (f.Truck) f.Truck.DirtLevel = 12f; }
                fugitives.Add(f);
            }
            if (fugitives.Count == 0) return false;
            Nat.Alarm("PRISON_ALARMS", true);
            alarmOn = true;
            try { Functions.RequestBackup(Prison, EBackupResponseType.Code3, EBackupUnitType.AirUnit); } catch { }
            lastTick = Game.GameTime;
            nextTip = Game.GameTime + 60000;
            Radio.Notify("Manhunt", fugitives.Count + " escaped: " + string.Join(", ", fugitives.ConvertAll(x => x.Name).ToArray()) + ". Search areas in orange. ~y~Y~s~ near a civilian to question them.");
            return true;
        }

        private void NextHideout(Fugitive f)
        {
            Vector3 from = f.Ped ? f.Ped.Position : Prison;
            Vector3 away = from + Vector3.Normalize(from - Prison) * Rnd.Range(350f, 700f);
            f.Hideout = Spawn.OnGround(away.Around2D(150f));
        }

        protected override void Tick()
        {
            Ped me = Me;
            float dt = (Game.GameTime - lastTick) / 1000f;
            lastTick = Game.GameTime;
            bool night = CoreRules.Night(Nat.Hours());
            if (alarmOn && Elapsed > 180000) { Nat.Alarm("PRISON_ALARMS", false); alarmOn = false; }
            int free = 0;
            foreach (Fugitive f in fugitives)
            {
                if (!Free(f.Ped)) { if (f.Area) { Scene.Unblip(f.Area); f.Area = null; } continue; }
                free++;
                if (f.Seen) continue;
                f.Radius = BlaineRules.Grow(f.Radius, dt);
                Move(f, me);
                float d = f.Ped.DistanceTo(me);
                if (f.Ped.IsInAnyVehicle(false) ? d < 120f : BlaineRules.Spotted(d, night, true)) Seen(f);
            }
            if (brain.Started) brain.Update();
            if (free == 0) { Finish(Report()); return; }
            if (Game.GameTime >= nextTip) { nextTip = Game.GameTime + (uint)Rnd.Int(55000, 95000); Tip(); }
            if (night && Game.GameTime >= nextThermal) { nextThermal = Game.GameTime + 45000; Thermal(me); }
            if (Game.IsKeyDown(Interact)) Question(me);
            if (Game.GameTime >= nextBlip) { nextBlip = Game.GameTime + 5000; Blips(); }
        }

        // Crouched, cover to cover, toward the next hideout; a parked farm truck is too good to pass up.
        private void Move(Fugitive f, Ped me)
        {
            if (Game.GameTime < f.NextTask) return;
            f.NextTask = Game.GameTime + 4000;
            Ped p = f.Ped;
            if (f.Truck && !f.StoleTruck && p.DistanceTo(f.Truck) < 40f && f.Truck.IsDriveable)
            {
                f.StoleTruck = true;
                p.Tasks.EnterVehicle(f.Truck, -1);
                GameFiber.StartNew(delegate
                {
                    GameFiber.Sleep(12000);
                    if (!Free(p) || !p.IsInAnyVehicle(false)) return;
                    Vehicle v = p.CurrentVehicle;
                    v.IsStolen = true;
                    Vector3 far = v.Position + Vector3.Normalize(v.Position - Prison) * 2500f;
                    p.Tasks.DriveToPosition(far, 28f, (VehicleDrivingFlags)Nat.StyleEscape, 30f);
                    BlaineRules.Lead(v.Position.X, v.Position.Y, ref f.Cx, ref f.Cy, ref f.Radius, .9f);
                    Radio.Notify("Vehicle theft", "A farmer reports the theft of his " + Radio.Describe(v) + " near " + Radio.Where(v.Position) + ". Probablement " + f.Name + ".");
                    Radio.Scanner("CITIZENS_REPORT_0" + Rnd.Int(1, 5) + " CRIME_GRAND_THEFT_AUTO_0" + Rnd.Int(1, 5));
                }, "FugitiveTruck");
                return;
            }
            if (p.IsInAnyVehicle(false)) return;
            if (p.DistanceTo(f.Hideout) < 15f) NextHideout(f);
            Nat.Stealth(p, me.DistanceTo(p) < 150f);
            p.Tasks.FollowNavigationMeshToPosition(f.Hideout, 0f, me.DistanceTo(p) < 120f ? 2.2f : 1.4f, 3f);
        }

        private void Seen(Fugitive f)
        {
            f.Seen = true;
            Nat.Stealth(f.Ped, false);
            if (f.Area) { Scene.Unblip(f.Area); f.Area = null; }
            Scene.Mark(f.Ped, Color.Red, f.Name);
            if (!f.Armed && Rnd.Chance(.35)) { f.Armed = true; f.Ped.Inventory.GiveNewWeapon("WEAPON_PISTOL", 40, true); }
            if (!brain.Started || !brain.Running)
            {
                brain = new PursuitBrain(BlaineRules.Profile("inmate"));
                brain.Start(new[] { f.Ped });
            }
            else brain.Add(f.Ped, false);
            Radio.Say("~r~" + f.Name + "~s~ spotted" + (f.Armed ? ", ~r~he is armed~s~" : "") + " !", 4000);
        }

        private Fugitive Nearest(Vector3 to)
        {
            Fugitive best = null;
            foreach (Fugitive f in fugitives)
                if (Free(f.Ped) && !f.Seen && (best == null || f.Ped.DistanceTo(to) < best.Ped.DistanceTo(to))) best = f;
            return best;
        }

        private void Tip()
        {
            Fugitive f = Nearest(Me.Position);
            if (f == null) return;
            float q = BlaineRules.WitnessQuality(Rnd.R.NextDouble());
            BlaineRules.Lead(f.Ped.Position.X, f.Ped.Position.Y, ref f.Cx, ref f.Cy, ref f.Radius, q);
            Radio.Notify("Call line", "A resident reports a man in orange clothing near " + Radio.Where(new Vector3(f.Cx, f.Cy, f.Ped.Position.Z)) + (q < .2f ? " (unreliable testimony)." : "."));
        }

        // FLIR from the air unit: a hot body in a cold field.
        private void Thermal(Ped me)
        {
            Fugitive f = Nearest(me.Position);
            if (f == null || f.Ped.DistanceTo(me) > 700f) return;
            BlaineRules.Lead(f.Ped.Position.X, f.Ped.Position.Y, ref f.Cx, ref f.Cy, ref f.Radius, 1f);
            Radio.Notify("Air 1 - thermal camera", "Isolated thermal signature, " + (int)f.Ped.DistanceTo(me) + " m from your position, heading " + CoreRules.CompassFr(Spawn.HeadingTo(me.Position, f.Ped.Position)) + ".");
        }

        private void Question(Ped me)
        {
            foreach (Ped c in me.GetNearbyPeds(8))
            {
                if (!c || !c.IsAlive || c.IsPlayer || !c.IsHuman || Functions.IsPedACop(c) || me.DistanceTo(c) > 4f) continue;
                if (fugitives.Exists(x => x.Ped == c)) return;
                Fugitive f = Nearest(c.Position);
                if (f == null) return;
                float q = BlaineRules.WitnessQuality(Rnd.R.NextDouble());
                if (q < .2f) { Radio.Say("~b~Witness~s~: No, I didn't see anything. Well... maybe a worker, over there?", 5000); return; }
                BlaineRules.Lead(f.Ped.Position.X, f.Ped.Position.Y, ref f.Cx, ref f.Cy, ref f.Radius, q);
                Radio.Say("~b~Witness~s~: A guy in orange, he was running toward the " + CoreRules.CompassFr(Spawn.HeadingTo(c.Position, f.Ped.Position)) + ". That was " + Rnd.Int(3, 15) + " minutes.", 6000);
                return;
            }
        }

        private void Blips()
        {
            foreach (Fugitive f in fugitives)
            {
                if (f.Seen || !Free(f.Ped)) continue;
                if (f.Area) Scene.Unblip(f.Area);
                Vector3 c = new Vector3(f.Cx, f.Cy, f.Ped.Position.Z);
                f.Area = Scene.Area(c, f.Radius, Color.Orange, "Search area - " + f.Name);
            }
        }

        private string Report()
        {
            int caught = 0, dead = 0;
            foreach (Fugitive f in fugitives) { if (!f.Ped) continue; if (f.Ped.IsDead) dead++; else if (Functions.IsPedArrested(f.Ped) || f.Ped.IsCuffed) caught++; }
            int loose = fugitives.Count - caught - dead;
            return "Bolingbroke escape: " + caught + " inmate(s) recaptured, " + dead + " abattu(s), " + loose + " still on the run (federal arrest warrant issued).";
        }

        protected override void Cleanup()
        {
            if (alarmOn) Nat.Alarm("PRISON_ALARMS", false);
            if (brain != null) brain.Stop();
        }
    }
}
