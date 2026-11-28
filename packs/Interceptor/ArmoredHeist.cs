using System.Collections.Generic;
using System.Drawing;
using CalloutCore;
using LSPD_First_Response;
using LSPD_First_Response.Engine.Scripting.Entities;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using Rage;
using Rage.Native;

namespace LSInterceptor
{
    // A cash-in-transit truck hijacked by a five-man crew: two in the armoured truck, three in an escort SUV.
    // The truck's company GPS pings every 10 s. On contact the escort rams pursuing units and the back-seat
    // gunmen fire from the windows; when the truck is crippled (or after 5 min) the crew bails and makes a stand.
    [CalloutInfo("[Interceptor] Armored truck attack - armed convoy", CalloutProbability.Low)]
    public sealed class ArmoredHeist : RealCallout
    {
        private static readonly string[] Crew = { "mp_g_m_pros_01", "g_m_m_chicold_01", "s_m_y_robber_01" };
        private static readonly string[] Escorts = { "baller", "granger", "cavalcade", "fq2", "huntley" };
        private static readonly string[] Guns = { "WEAPON_CARBINERIFLE", "WEAPON_ASSAULTRIFLE", "WEAPON_SMG", "WEAPON_PUMPSHOTGUN" };

        private Vector3 origin, startAt;
        private float startHeading;
        private Vehicle truck, suv;
        private readonly List<Ped> crew = new List<Ped>();
        private Ped truckDriver, suvDriver;
        private Tracker gps;
        private PursuitBrain brain;
        private bool stand, shotsReported;
        private RelationshipGroup gang;

        public override bool OnBeforeCalloutDisplayed()
        {
            if (!Spawn.RoadAway(Me.Position, 650f, 1000f, null, out startAt, out startHeading)) return false;
            origin = World.GetNextPositionOnStreet(startAt - MathHelper.ConvertHeadingToDirection(startHeading) * 120f);
            CalloutPosition = origin;
            ShowCalloutAreaBlipBeforeAccepting(origin, 120f);
            AddMinimumDistanceCheck(400f, origin);
            CalloutMessage = "Armed attack on an armored truck";
            CalloutAdvisory = "5 heavily armed suspects, body armor. One wounded guard. Code 3, backup on the way.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " WE_HAVE_0" + Rnd.Int(1, 3) + " CRIME_ROBBERY_0" + Rnd.Int(1, 5) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_99_0" + Rnd.Int(1, 4), origin);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            truck = Spawn.Car(Scene, new[] { "stockade" }, startAt, startHeading);
            if (!truck) return false;
            Nat.Ground(truck);
            Vector3 back = MathHelper.ConvertHeadingToDirection(startHeading) * -14f;
            suv = Spawn.Car(Scene, Escorts, World.GetNextPositionOnStreet(startAt + back), startHeading);
            if (!suv) return false;
            Nat.Ground(suv);
            suv.Windows[0].RollDown(); suv.Windows[1].RollDown(); suv.Windows[2].RollDown(); suv.Windows[3].RollDown();

            gang = new RelationshipGroup("ARMORED_CREW");
            Game.SetRelationshipBetweenRelationshipGroups(gang, RelationshipGroup.Cop, (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups(RelationshipGroup.Cop, gang, (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups(gang, "PLAYER", (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups("PLAYER", gang, (Relationship)5);

            brain = new PursuitBrain(InterceptorRules.Profile("heist"));
            truckDriver = Robber(truck, -1, false);
            Robber(truck, 0, true);
            suvDriver = Robber(suv, -1, false);
            Robber(suv, 1, true);
            Robber(suv, 2, true);
            if (!truckDriver || !suvDriver) return false;
            brain.Rammer = suvDriver;

            Nat.Driver(truckDriver, .85f, .7f);
            Vector3 hideout = World.GetNextPositionOnStreet(startAt + MathHelper.ConvertHeadingToDirection(startHeading) * 1600f);
            truckDriver.Tasks.DriveToPosition(hideout, 30f, (VehicleDrivingFlags)Nat.StyleEscape, 20f);
            try { NativeFunction.Natives.TASK_VEHICLE_ESCORT(suvDriver, suv, truck, -1, 34f, Nat.StyleEscape, 9f, 0, 20f); }
            catch { suvDriver.Tasks.DriveToPosition(hideout, 30f, (VehicleDrivingFlags)Nat.StyleEscape, 20f); }
            Nat.ForwardSpeed(truck, 18f); Nat.ForwardSpeed(suv, 18f);

            // The wounded guard at the robbery site; LSPDFR sends a real ambulance.
            Ped guard = Spawn.Person(Scene, new[] { "s_m_m_armoured_01", "s_m_m_security_01" }, Spawn.OnGround(origin.Around2D(4f)), 0f);
            if (guard)
            {
                guard.Health = 130;
                guard.Tasks.PlayAnimation("combat@damage@writhe", "writhe_loop", 1f, (AnimationFlags)1);
                try { Functions.RequestBackup(origin, EBackupResponseType.Code3, EBackupUnitType.Ambulance); } catch { }
            }

            gps = new Tracker(Scene, "Truck GPS", Color.Orange);
            gps.Ping(truck.Position, InterceptorRules.PingError(truck.DistanceTo(Me)));
            gps.NextPing = Game.GameTime + InterceptorRules.PingMs;
            Radio.Notify("Armored truck", "Stockade truck followed by a " + Radio.Describe(suv) + ". Cash-in-transit company: GPS beacon active. Very dangerous suspects.");
            return true;
        }

        private Ped Robber(Vehicle v, int seat, bool shooter)
        {
            Ped p = Spawn.Into(Scene, v, Crew, seat);
            if (!p) return null;
            p.RelationshipGroup = gang;
            p.Armor = 100;
            p.Accuracy = 22;
            p.KeepTasks = true;
            p.Inventory.GiveNewWeapon(Rnd.Pick(Guns), 600, true);
            Nat.Combat(p, 2, 1, 2);
            try { Functions.AddPedContraband(p, ContrabandType.Weapon, "Unregistered assault rifle"); } catch { }
            brain.Add(p, shooter);
            crew.Add(p);
            return p;
        }

        protected override void Tick()
        {
            Ped me = Me;
            if (!brain.Started)
            {
                if (!truck || !Alive(truckDriver)) { brain.Start(); return; }
                if (InterceptorRules.Visual(truck.DistanceTo(me), CoreRules.Night(Nat.Hours())) || (suv && InterceptorRules.Visual(suv.DistanceTo(me), false)))
                {
                    gps.Clear();
                    Scene.Mark(truck, Color.Red, "Armored truck");
                    if (suv) Scene.Mark(suv, Color.Red, "Escort vehicle");
                    brain.Start();
                    try { Functions.RequestBackup(me.Position, EBackupResponseType.Pursuit, EBackupUnitType.LocalUnit); } catch { }
                    return;
                }
                if (Game.GameTime >= gps.NextPing)
                {
                    gps.NextPing = Game.GameTime + InterceptorRules.PingMs;
                    gps.Ping(truck.Position, InterceptorRules.PingError(truck.DistanceTo(me)));
                }
                return;
            }
            brain.Update();
            if (!shotsReported && brain.Seconds > 8)
            {
                shotsReported = true;
                Radio.Scanner("OFFICERS_REPORT_0" + Rnd.Int(1, 4) + " CRIME_SHOTS_FIRED_AT_AN_OFFICER_0" + Rnd.Int(1, 4) + " UNITS_RESPOND_CODE_99_0" + Rnd.Int(1, 4));
            }
            if (!stand && InterceptorRules.MakeStand(brain.Seconds, truck ? truck.EngineHealth : 0f, truck && truck.IsDriveable)) MakeStand(me);
            if (!brain.AnyFree) Finish(Report());
            else if (!brain.Running && !stand) Finish(Report());
        }

        // Out of the vehicles, behind the doors, fighting it out. NOOSE rolls.
        private void MakeStand(Ped me)
        {
            stand = true;
            foreach (Ped p in crew)
            {
                if (!Free(p)) continue;
                Functions.SetPursuitDisableAIForPed(p, true);
                Vehicle v = p.IsInAnyVehicle(false) ? p.CurrentVehicle : null;
                if (v) Nat.Bail(p, v);
                Nat.CombatAround(p, 90f);
            }
            Radio.Say("~r~The robbers abandon the vehicles and open fire!", 5000);
            Radio.Scanner("ATTENTION_ALL_SWAT_UNITS_0" + Rnd.Int(1, 3) + " CRIME_OFFICER_IN_NEED_OF_ASSISTANCE_0" + Rnd.Int(1, 5) + " UNITS_RESPOND_CODE_99_0" + Rnd.Int(1, 4));
            try { Functions.RequestBackup(me.Position, EBackupResponseType.Code3, EBackupUnitType.NooseTeam); } catch { }
        }

        private string Report()
        {
            int caught = brain.Count(p => Functions.IsPedArrested(p) || p.IsCuffed);
            int dead = brain.Count(p => p.IsDead);
            string money = (Rnd.Int(18, 61) * 25000).ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
            return "Armored truck attack: " + caught + " interpelle(s), " + dead + " neutralized on " + crew.Count + ". Funds recovered: " + money + " $. Investigation handed to the Major Crimes Unit.";
        }

        protected override void Cleanup()
        {
            if (brain != null) brain.Stop();
        }
    }
}
