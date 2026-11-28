using System.Collections.Generic;
using CalloutCore;
using Rage;

namespace LSMajorIncident
{
    // A responding fire engine or ambulance with its crew.
    public sealed class Unit
    {
        public Vehicle Truck;
        public readonly List<Ped> Crew = new List<Ped>();
        public Vector3 Staging;
        public bool Arrived, Leaving;
        public uint Dispatched;
    }

    public sealed class Patient
    {
        public Ped Ped;
        public Triage Level;
        public bool Trapped, Treated, Loaded, Claimed;
        public Vehicle Car;
    }

    public static class Responders
    {
        private static readonly string[] FireTrucks = { "firetruk" };
        private static readonly string[] Ambulances = { "ambulance" };
        private static readonly string[] Firemen = { "s_m_y_fireman_01" };
        private static readonly string[] Medics = { "s_m_m_paramedic_01" };
        private static readonly Vector3[] Hospitals =
        {
            new Vector3(298.6f, -584.5f, 43.3f), new Vector3(340.4f, -1396.0f, 32.5f), new Vector3(-449.7f, -340.8f, 34.5f),
            new Vector3(1839.6f, 3672.9f, 34.3f), new Vector3(-247.8f, 6331.5f, 32.4f)
        };

        // Rolls code 3 from a few hundred metres out, like a real unit coming from its station.
        public static Unit Dispatch(Scene s, bool fire, Vector3 scene, float min, float max)
        {
            Vector3 at; float h;
            if (!Spawn.RoadAway(scene, min, max, null, out at, out h)) return null;
            Vehicle v = Spawn.Car(s, fire ? FireTrucks : Ambulances, at, h);
            if (!v) return null;
            Nat.Ground(v);
            Unit u = new Unit { Truck = v, Staging = World.GetNextPositionOnStreet(scene.Around2D(fire ? 16f : 24f)), Dispatched = Game.GameTime };
            int seats = fire ? 4 : 2;
            for (int i = 0; i < seats; i++)
            {
                Ped p = Spawn.Into(s, v, fire ? Firemen : Medics, i - 1);
                if (p) u.Crew.Add(p);
            }
            if (u.Crew.Count == 0) return null;
            if (fire) foreach (Ped p in u.Crew) p.Inventory.GiveNewWeapon("WEAPON_FIREEXTINGUISHER", 2000, true);
            v.IsSirenOn = true;
            u.Crew[0].Tasks.DriveToPosition(u.Staging, 24f, (VehicleDrivingFlags)Nat.StyleCode3, 12f);
            return u;
        }

        // Returns true on the tick the crew gets out at the scene. A unit stuck in traffic for 2.5 min is
        // moved to the staging point while the player is not looking at it.
        public static bool Arrive(Unit u, Ped me)
        {
            if (u == null || u.Arrived || !u.Truck) return false;
            bool there = u.Truck.DistanceTo(u.Staging) < 18f;
            if (!there && Game.GameTime - u.Dispatched > 150000 && me.DistanceTo(u.Staging) > 70f && me.DistanceTo(u.Truck) > 70f)
            {
                u.Truck.Position = u.Staging;
                there = true;
            }
            if (!there) return false;
            u.Arrived = true;
            u.Truck.IsSirenSilent = true;
            foreach (Ped p in u.Crew) if (p && p.IsAlive) p.Tasks.LeaveVehicle((LeaveVehicleFlags)0);
            return true;
        }

        public static void ToHospital(Unit u)
        {
            if (u == null || u.Leaving || !u.Truck) return;
            u.Leaving = true;
            Vector3 best = Hospitals[0];
            foreach (Vector3 hsp in Hospitals) if (u.Truck.DistanceTo(hsp) < u.Truck.DistanceTo(best)) best = hsp;
            for (int i = 0; i < u.Crew.Count && i < 2; i++) if (u.Crew[i] && u.Crew[i].IsAlive) u.Crew[i].WarpIntoVehicle(u.Truck, i - 1);
            u.Truck.IsSirenSilent = false;
            if (u.Crew.Count > 0 && u.Crew[0]) u.Crew[0].Tasks.DriveToPosition(best, 26f, (VehicleDrivingFlags)Nat.StyleCode3, 15f);
        }
    }

    // Firefighters walk to each fire, spray it with their extinguisher for 9 s, then it is out.
    public sealed class FireCrew
    {
        private sealed class Man { public Ped P; public int State; public uint Until; public Vector3 Target; }
        private readonly List<Man> men = new List<Man>();

        public void Join(Unit u) { foreach (Ped p in u.Crew) if (p) men.Add(new Man { P = p }); }
        public int Spraying { get { int n = 0; foreach (Man m in men) if (m.State == 2 && m.P && m.P.IsAlive) n++; return n; } }

        public void Update(List<Vector3> fires)
        {
            uint now = Game.GameTime;
            foreach (Man m in men)
            {
                if (!m.P || !m.P.IsAlive || m.P.IsInAnyVehicle(false)) continue;
                if (m.State == 0)
                {
                    if (fires.Count == 0) continue;
                    m.Target = fires[0];
                    foreach (Vector3 f in fires) if (m.P.DistanceTo(f) < m.P.DistanceTo(m.Target)) m.Target = f;
                    m.P.Tasks.FollowNavigationMeshToPosition(m.Target, 0f, 1.8f, 5f);
                    m.State = 1; m.Until = now + 30000;
                }
                else if (m.State == 1)
                {
                    if (m.P.DistanceTo(m.Target) < 7f) { m.P.Face(m.Target); Nat.ShootAt(m.P, m.Target, 9000); m.State = 2; m.Until = now + 9000; }
                    else if (now > m.Until) m.State = 0;
                }
                else if (now > m.Until)
                {
                    Nat.StopFires(m.Target, 5f);
                    fires.Remove(m.Target);
                    m.P.Tasks.Clear();
                    m.State = 0;
                }
            }
        }

        // Jaws of life on a trapped occupant the officer has not reached: 12 s of cutting.
        public Ped Free() { foreach (Man m in men) if (m.State == 0 && m.P && m.P.IsAlive && !m.P.IsInAnyVehicle(false)) return m.P; return null; }
    }

    // Paramedics triage patients by priority, treat them on the spot and load the serious ones.
    public sealed class MedicCrew
    {
        private sealed class Medic { public Ped P; public Patient Target; public int State; public uint Until; }
        private readonly List<Medic> medics = new List<Medic>();
        private readonly List<Unit> units = new List<Unit>();

        public void Join(Unit u) { units.Add(u); foreach (Ped p in u.Crew) if (p) medics.Add(new Medic { P = p }); }

        public void Update(List<Patient> patients)
        {
            uint now = Game.GameTime;
            foreach (Medic m in medics)
            {
                if (!m.P || !m.P.IsAlive || m.P.IsInAnyVehicle(false)) continue;
                if (m.State == 0)
                {
                    Patient best = null;
                    foreach (Patient p in patients)
                    {
                        if (p.Claimed || p.Treated || p.Trapped || p.Level == Triage.Deceased || !p.Ped) continue;
                        if (best == null || p.Level > best.Level || (p.Level == best.Level && m.P.DistanceTo(p.Ped) < m.P.DistanceTo(best.Ped))) best = p;
                    }
                    if (best == null) continue;
                    best.Claimed = true;
                    m.Target = best;
                    m.P.Tasks.FollowNavigationMeshToPosition(best.Ped.Position, 0f, 2.2f, 1.2f);
                    m.State = 1; m.Until = now + 30000;
                }
                else if (m.State == 1)
                {
                    if (!m.Target.Ped) { m.State = 0; continue; }
                    if (m.P.DistanceTo(m.Target.Ped) < 2.4f)
                    {
                        m.P.Face(m.Target.Ped);
                        if (m.Target.Level == Triage.Immediate)
                        {
                            m.P.Tasks.PlayAnimation("mini@cpr@char_a@cpr_str", "cpr_pumpchest", 1f, (AnimationFlags)1);
                            m.Target.Ped.Tasks.PlayAnimation("mini@cpr@char_b@cpr_str", "cpr_pumpchest", 1f, (AnimationFlags)1);
                        }
                        else m.P.Tasks.PlayAnimation("amb@medic@standing@kneel@base", "base", 1f, (AnimationFlags)1);
                        m.State = 2; m.Until = now + (uint)IncidentRules.TreatMs(m.Target.Level);
                    }
                    else if (now > m.Until) { m.Target.Claimed = false; m.State = 0; }
                }
                else if (now > m.Until)
                {
                    m.P.Tasks.Clear();
                    Patient t = m.Target;
                    t.Treated = true;
                    if (t.Ped)
                    {
                        t.Ped.Tasks.ClearImmediately();
                        if (t.Level == Triage.Minor) Nat.Scenario(t.Ped, "WORLD_HUMAN_STAND_IMPATIENT");
                        else Load(t);
                    }
                    m.State = 0;
                }
            }
            foreach (Unit u in units)
                if (u.Arrived && !u.Leaving && u.Truck && !u.Truck.IsSeatFree(1) && (!u.Truck.IsSeatFree(2) || !Waiting(patients))) Responders.ToHospital(u);
        }

        private void Load(Patient t)
        {
            foreach (Unit u in units)
            {
                if (u.Leaving || !u.Truck) continue;
                for (int seat = 1; seat <= 2; seat++)
                {
                    if (!u.Truck.IsSeatFree(seat)) continue;
                    t.Ped.WarpIntoVehicle(u.Truck, seat);
                    t.Loaded = true;
                    return;
                }
            }
            Nat.Scenario(t.Ped, "WORLD_HUMAN_STUPOR");   // waits for the next ambulance
        }

        private static bool Waiting(List<Patient> patients)
        {
            foreach (Patient p in patients) if (!p.Loaded && p.Level != Triage.Minor && p.Level != Triage.Deceased) return true;
            return false;
        }
    }
}
