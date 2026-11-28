using System.Collections.Generic;
using System.Drawing;
using CalloutCore;
using LSPD_First_Response.Engine.Scripting.Entities;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace LSMajorIncident
{
    // Chain-reaction pileup on a freeway. The cause follows the real weather and hour (fog, rain, drunk driver,
    // phone). 5-12 wrecks with a jackknifed box truck, burning engines, one car on its roof, START-triaged victims,
    // occupants trapped in their seats. The freeway is closed and coned off; two ambulances and an engine roll code 3,
    // firefighters put the fires out, medics treat by priority and transport to the nearest hospital.
    // Hold Y 4 s at a wreck to pull a trapped occupant out yourself. The at-fault driver may try to walk away.
    [CalloutInfo("[Major Incident] Chain-reaction pileup on the freeway", CalloutProbability.Medium)]
    public sealed class FreewayPileup : RealCallout
    {
        private static readonly string[] Cars = { "asea", "asterope", "premier", "primo", "stanier", "washington", "tailgater", "ingot", "fugitive", "baller", "granger", "rocoto", "minivan", "issi2", "blista" };
        private static readonly string[] Trucks = { "mule", "benson", "pounder" };
        private static readonly string[] People = { "a_m_y_business_01", "a_f_y_business_02", "a_m_m_bevhills_01", "a_f_m_downtown_01", "a_m_y_hipster_02", "a_f_y_tourist_01", "a_m_m_salton_02", "a_f_y_eastsa_01" };

        private Vector3 at; private float heading;
        private Cause cause;
        private readonly List<Vehicle> wrecks = new List<Vehicle>();
        private readonly List<Patient> patients = new List<Patient>();
        private readonly List<Vector3> fires = new List<Vector3>();
        private readonly List<Unit> units = new List<Unit>();
        private readonly FireCrew fireCrew = new FireCrew();
        private readonly MedicCrew medics = new MedicCrew();
        private Ped culprit;
        private PursuitBrain footChase;
        private bool onScene, culpritChecked, conesDone;
        private Vehicle burning;
        private uint explodeAt;
        private int rescuedByPlayer, rescuedByFire;
        private uint fireFreeing;

        public override bool OnBeforeCalloutDisplayed()
        {
            if (!Spawn.RoadAway(Me.Position, 600f, 1500f, s => s.Contains("Fwy"), out at, out heading)
                && !Spawn.RoadAway(Me.Position, 500f, 1200f, s => s.Contains("Hwy") || s.Contains("Ave") || s.Contains("Blvd"), out at, out heading)) return false;
            cause = IncidentRules.PileupCause(Nat.Weather(), Nat.Rain(), Nat.Hours());
            CalloutPosition = at;
            ShowCalloutAreaBlipBeforeAccepting(at, 80f);
            AddMinimumDistanceCheck(350f, at);
            CalloutMessage = "Chain-reaction pileup - many injured";
            CalloutAdvisory = "Probable cause: " + IncidentRules.CauseText(cause) + ". Trapped victims reported.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " CITIZENS_REPORT_0" + Rnd.Int(1, 5) + " CRIME_HIT_AND_RUN_0" + Rnd.Int(1, 4) + " IN_OR_ON_POSITION CRIME_AMBULANCE_REQUESTED_0" + Rnd.Int(1, 4) + " UNITS_RESPOND_CODE_03_0" + Rnd.Int(1, 3), at);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            Vector3 fwd = MathHelper.ConvertHeadingToDirection(heading), right = new Vector3(fwd.Y, -fwd.X, 0f);
            int n = IncidentRules.PileupSize(cause, Main.Cfg.Int("Carambolage", "VehiculesMax", 12), Rnd.R.NextDouble());
            for (int i = 0; i < n; i++)
            {
                float along, lateral, yaw;
                IncidentRules.Slot(i, Rnd.R.NextDouble(), Rnd.R.NextDouble(), out along, out lateral, out yaw);
                Vector3 p = Spawn.OnGround(at - fwd * along + right * lateral);
                bool truck = i == n / 2;
                Vehicle v = Spawn.Car(Scene, truck ? Trucks : Cars, p, heading + (truck ? 70f : yaw));
                if (!v) continue;
                Nat.Ground(v);
                Wreck(v, i, n);
                wrecks.Add(v);
                Occupants(v, i == 0);
            }
            if (wrecks.Count < 3) return false;
            Bystanders(right);
            Scene.CloseRoads(at - fwd * (n * 3.5f), 70f + n * 4f);
            HazardAt = at - fwd * (n * 3.5f); HazardRadius = 90f;
            Scene.Area(HazardAt, 60f, Color.Orange, "Pileup");
            units.Add(Responders.Dispatch(Scene, true, at, 500f, 800f));
            units.Add(Responders.Dispatch(Scene, false, at, 550f, 900f));
            units.Add(Responders.Dispatch(Scene, false, at, 700f, 1100f));
            units.RemoveAll(u => u == null);
            Radio.Notify("Pileup", wrecks.Count + " vehicles, " + patients.Count + " victims. Freeway closed by the CHP. Firefighters and 2 ambulances on their way.");
            return true;
        }

        private void Wreck(Vehicle v, int i, int n)
        {
            v.IsEngineOn = i > 1 && Rnd.Chance(.4);
            v.EngineHealth = Rnd.Range(-200f, 400f);
            v.Deform(new Vector3(0f, 2f, 0f), 2.5f, Rnd.Range(180f, 420f));
            if (i > 0) v.Deform(new Vector3(0f, -2.2f, 0f), 2.2f, Rnd.Range(120f, 300f));
            v.Windows[0].Smash();
            if (Rnd.Chance(.5)) v.Doors[0].Open(true);
            v.DirtLevel = 9f;
            if (i == 1 || (cause == Cause.Fog && i == 4)) { fires.Add(v.FrontPosition); Scene.Fire(v.FrontPosition, 3, false); if (burning == null) burning = v; }
            if (i == n - 2) v.SetRotationRoll(178f);   // on its roof
        }

        private void Occupants(Vehicle v, bool headOfChain)
        {
            Triage t = IncidentRules.TriageOf(cause, Rnd.R.NextDouble());
            Patient p = new Patient { Level = t, Car = v };
            bool trapped = t == Triage.Immediate || (t == Triage.Delayed && Rnd.Chance(.4));
            if (trapped || t == Triage.Deceased)
            {
                p.Ped = Spawn.Into(Scene, v, People, -1);
                p.Trapped = trapped;
            }
            else
            {
                Vector3 side = v.LeftPosition + (v.LeftPosition - v.Position) * 1.2f;
                p.Ped = Spawn.Person(Scene, People, Spawn.OnGround(side), v.Heading + 90f);
            }
            if (!p.Ped) return;
            if (t == Triage.Deceased) { p.Ped.Kill(); patients.Add(p); return; }
            p.Ped.Health = t == Triage.Immediate ? 115 : (t == Triage.Delayed ? 140 : 175);
            if (!p.Trapped) Pose(p);
            patients.Add(p);
            if (headOfChain && t != Triage.Immediate)
            {
                culprit = p.Ped;
                try { if (cause == Cause.Night) Functions.AddPedContraband(culprit, ContrabandType.Misc, "Half-empty whisky bottle"); } catch { }
            }
        }

        private static void Pose(Patient p)
        {
            if (p.Level == Triage.Minor) Nat.Scenario(p.Ped, "WORLD_HUMAN_STUPOR");
            else p.Ped.Tasks.PlayAnimation("combat@damage@writhe", "writhe_loop", 1f, (AnimationFlags)1);
        }

        private void Bystanders(Vector3 right)
        {
            for (int i = 0; i < 4; i++)
            {
                Ped b = Spawn.Person(Scene, People, Spawn.OnGround(at + right * (i % 2 == 0 ? 12f : -12f) + new Vector3(Rnd.Range(-8f, 8f), Rnd.Range(-8f, 8f), 0f)), heading + 90f);
                if (b) Nat.Scenario(b, "WORLD_HUMAN_MOBILE_FILM_SHOCKING");
            }
        }

        protected override void Tick()
        {
            Ped me = Me;
            foreach (Unit u in units)
                if (Responders.Arrive(u, me)) { if (u.Crew.Count > 2) fireCrew.Join(u); else medics.Join(u); }
            Vector3 spread;   // fire that spread from the first wrecks: send the crew to it
            if (fires.Count == 0 && Nat.FiresNear(HazardAt, 60f) > 0 && Nat.ClosestFire(HazardAt, out spread) && spread.DistanceTo(HazardAt) < 60f) fires.Add(spread);
            fireCrew.Update(fires);
            medics.Update(patients);
            if (!onScene && me.DistanceTo(at) < 70f) OnScene();
            if (onScene) { Rescue(me); Culprit(me); FireRescue(); Secondary(); }
            if (footChase != null) footChase.Update();
            if (onScene && Done()) Finish(Report());
        }

        private void OnScene()
        {
            onScene = true;
            explodeAt = Game.GameTime + 75000;
            Radio.Say("Secure the area. ~y~Hold Y~s~ near a wreck to free a trapped victim.", 7000);
            if (!conesDone)
            {
                conesDone = true;
                Vector3 fwd = MathHelper.ConvertHeadingToDirection(heading), right = new Vector3(fwd.Y, -fwd.X, 0f);
                for (int i = 0; i < 7; i++)
                {
                    Vector3 c = Spawn.OnGround(at + fwd * (25f + i * 6f) + right * (-6f + i * 2f));
                    Scene.Prop("prop_roadcone02a", c, heading);
                }
            }
        }

        private void Rescue(Ped me)
        {
            foreach (Patient p in patients)
            {
                if (!p.Trapped || !p.Ped || !p.Car || me.DistanceTo(p.Car) > 3.5f) continue;
                Radio.Help("~y~Hold Y~s~ to cut the victim out.");
                if (!Held(4000)) return;
                Extract(p);
                rescuedByPlayer++;
                Radio.Say("Victim freed. Keep them still until help arrives.", 4000);
                return;
            }
        }

        private void Extract(Patient p)
        {
            p.Trapped = false;
            p.Ped.Tasks.ClearImmediately();
            p.Ped.Position = Spawn.OnGround(p.Car.LeftPosition + (p.Car.LeftPosition - p.Car.Position));
            Pose(p);
        }

        // Firefighters cut out anyone still trapped once the fires are under control.
        private void FireRescue()
        {
            Patient target = patients.Find(x => x.Trapped && x.Ped && x.Car);
            if (target == null) return;
            if (fireFreeing == 0)
            {
                Ped f = fireCrew.Free();
                if (f == null || fires.Count > 0) return;
                f.Tasks.FollowNavigationMeshToPosition(target.Car.LeftPosition, 0f, 1.6f, 1f);
                Nat.Scenario(f, "WORLD_HUMAN_WELDING");
                fireFreeing = Game.GameTime + 20000;
            }
            else if (Game.GameTime > fireFreeing)
            {
                Extract(target);
                rescuedByFire++;
                fireFreeing = 0;
            }
        }

        private void Culprit(Ped me)
        {
            if (culpritChecked || !Alive(culprit) || me.DistanceTo(culprit) > 30f) return;
            culpritChecked = true;
            if (!Rnd.Chance(cause == Cause.Night ? .7 : .25)) return;
            culprit.Tasks.ClearImmediately();
            footChase = new PursuitBrain(new PursuitProfile { MaxCarjacks = 0, AirUnit = false, Resistance = .4f });
            footChase.Start(new[] { culprit });
            Radio.Say("~r~The at-fault driver is fleeing on foot!", 4000);
        }

        // An unattended engine fire spreads to the fuel tank.
        private void Secondary()
        {
            if (burning == null || explodeAt == 0 || Game.GameTime < explodeAt) return;
            explodeAt = 0;
            if (!burning || Nat.FiresNear(burning.Position, 5f) == 0) return;
            burning.Explode(false);
            Radio.Say("~r~Fuel tank explosion!", 3000);
        }

        private bool Done()
        {
            if (fires.Count > 0 || fireFreeing != 0) return false;
            if (footChase != null && footChase.Running) return false;
            foreach (Patient p in patients)
                if (p.Ped && p.Level != Triage.Deceased && !p.Treated) return false;
            foreach (Unit u in units) if (u.Crew.Count <= 2 && !u.Leaving && u.Arrived && u.Truck && !u.Truck.IsSeatFree(1)) return false;
            return true;
        }

        private string Report()
        {
            int dead = 0, evac = 0, minor = 0;
            foreach (Patient p in patients)
            {
                if (p.Level == Triage.Deceased || (p.Ped && p.Ped.IsDead)) dead++;
                else if (p.Loaded) evac++;
                else minor++;
            }
            return "Pileup: " + wrecks.Count + " vehicles, " + evac + " injured evacuated, " + minor + " minor treated on the spot, " + dead + " deces. "
                + "Extrications: " + rescuedByPlayer + " by you, " + rescuedByFire + " by the firefighters. Cause: " + IncidentRules.CauseText(cause) + ".";
        }

        protected override void Cleanup()
        {
            if (footChase != null) footChase.Stop();
        }
    }
}
