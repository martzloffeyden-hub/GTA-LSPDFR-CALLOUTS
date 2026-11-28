using System;
using System.Collections.Generic;
using System.Globalization;
using LSPD_First_Response.Mod.API;
using Rage;
using Rage.Native;

namespace CalloutCore
{
    public static class Log
    {
        public static string Tag = "Callouts";
        private static readonly HashSet<string> once = new HashSet<string>();
        public static void Info(string m) { try { Game.LogTrivial("[" + Tag + "] " + m); } catch { } }
        public static void Once(string key, string m) { if (once.Add(key)) Info(m); }
    }

    public static class Rnd
    {
        public static readonly Random R = new Random();
        public static bool Chance(double p) { return R.NextDouble() < p; }
        public static float Range(float a, float b) { return a + (float)R.NextDouble() * (b - a); }
        public static int Int(int a, int bExclusive) { return R.Next(a, bExclusive); }
        public static T Pick<T>(T[] list) { return list[R.Next(list.Length)]; }
    }

    // Natives through RPH's dynamic invoker by canonical name, the way the installed packs call them.
    // A missing name or a failed call is logged once and skipped: a cosmetic effect never kills a callout.
    public static class Nat
    {
        public const int FullAuto = unchecked((int)0xC6EE6B4C);
        public const int StyleNormal = 786603, StyleCode3 = 787004, StyleEscape = 787260, StyleOffroad = 4981564;

        private static void Try(string name, Action a)
        {
            try { a(); } catch (Exception e) { Log.Once(name, "NATIVE " + name + " ignored: " + e.Message); }
        }

        private static T Get<T>(string name, Func<T> f, T fallback)
        {
            try { return f(); } catch (Exception e) { Log.Once(name, "NATIVE " + name + " ignored: " + e.Message); return fallback; }
        }

        public static void ForwardSpeed(Vehicle v, float ms) { Try("SET_VEHICLE_FORWARD_SPEED", () => NativeFunction.Natives.SET_VEHICLE_FORWARD_SPEED(v, ms)); }
        public static void MaxSpeed(Vehicle v, float ms) { Try("SET_VEHICLE_MAX_SPEED", () => NativeFunction.Natives.SET_VEHICLE_MAX_SPEED(v, ms)); }
        public static void Lights(Vehicle v, int mode) { Try("SET_VEHICLE_LIGHTS", () => NativeFunction.Natives.SET_VEHICLE_LIGHTS(v, mode)); }
        public static void BurstTire(Vehicle v, int wheel) { Try("SET_VEHICLE_TYRE_BURST", () => NativeFunction.Natives.SET_VEHICLE_TYRE_BURST(v, wheel, true, 1000f)); }
        public static void Burnout(Vehicle v, bool on) { Try("SET_VEHICLE_BURNOUT", () => NativeFunction.Natives.SET_VEHICLE_BURNOUT(v, on)); }
        public static void Horn(Vehicle v, int ms) { Try("START_VEHICLE_HORN", () => NativeFunction.Natives.START_VEHICLE_HORN(v, ms, 0, false)); }
        public static void Ground(Vehicle v) { Try("SET_VEHICLE_ON_GROUND_PROPERLY", () => NativeFunction.Natives.SET_VEHICLE_ON_GROUND_PROPERLY(v, 5f)); }
        public static void AttachTrailer(Vehicle truck, Vehicle trailer) { Try("ATTACH_VEHICLE_TO_TRAILER", () => NativeFunction.Natives.ATTACH_VEHICLE_TO_TRAILER(truck, trailer, 1f)); }

        // Street-legal build of a stolen exotic or a racer: engine, brakes, gearbox, suspension, turbo.
        public static void Tune(Vehicle v)
        {
            Try("SET_VEHICLE_MOD_KIT", () => NativeFunction.Natives.SET_VEHICLE_MOD_KIT(v, 0));
            Try("SET_VEHICLE_MOD", () =>
            {
                NativeFunction.Natives.SET_VEHICLE_MOD(v, 11, 3, false);
                NativeFunction.Natives.SET_VEHICLE_MOD(v, 12, 2, false);
                NativeFunction.Natives.SET_VEHICLE_MOD(v, 13, 2, false);
                NativeFunction.Natives.SET_VEHICLE_MOD(v, 15, 2, false);
            });
            Try("TOGGLE_VEHICLE_MOD", () => NativeFunction.Natives.TOGGLE_VEHICLE_MOD(v, 18, true));
        }

        public static void Driver(Ped p, float ability, float aggressiveness)
        {
            Try("SET_DRIVER_ABILITY", () => NativeFunction.Natives.SET_DRIVER_ABILITY(p, ability));
            Try("SET_DRIVER_AGGRESSIVENESS", () => NativeFunction.Natives.SET_DRIVER_AGGRESSIVENESS(p, aggressiveness));
        }

        public static void Wander(Ped p, Vehicle v, float speed, int style) { Try("TASK_VEHICLE_DRIVE_WANDER", () => NativeFunction.Natives.TASK_VEHICLE_DRIVE_WANDER(p, v, speed, style)); }
        public static void CombatAttr(Ped p, int attr, bool on) { Try("SET_PED_COMBAT_ATTRIBUTES", () => NativeFunction.Natives.SET_PED_COMBAT_ATTRIBUTES(p, attr, on)); }
        public static void FleeAttr(Ped p, int attr, bool on) { Try("SET_PED_FLEE_ATTRIBUTES", () => NativeFunction.Natives.SET_PED_FLEE_ATTRIBUTES(p, attr, on)); }
        public static void ConfigFlag(Ped p, int flag, bool on) { Try("SET_PED_CONFIG_FLAG", () => NativeFunction.Natives.SET_PED_CONFIG_FLAG(p, flag, on)); }

        // ability 0-2, range 0-2 (near/medium/far), movement 0-3 (stationary/defensive/advance/flank)
        public static void Combat(Ped p, int ability, int range, int movement)
        {
            Try("SET_PED_COMBAT_ABILITY", () => NativeFunction.Natives.SET_PED_COMBAT_ABILITY(p, ability));
            Try("SET_PED_COMBAT_RANGE", () => NativeFunction.Natives.SET_PED_COMBAT_RANGE(p, range));
            Try("SET_PED_COMBAT_MOVEMENT", () => NativeFunction.Natives.SET_PED_COMBAT_MOVEMENT(p, movement));
            Try("SET_PED_FIRING_PATTERN", () => NativeFunction.Natives.SET_PED_FIRING_PATTERN(p, FullAuto));
        }

        public static void CombatPed(Ped p, Ped target) { Try("TASK_COMBAT_PED", () => NativeFunction.Natives.TASK_COMBAT_PED(p, target, 0, 16)); }
        public static void CombatAround(Ped p, float radius) { Try("TASK_COMBAT_HATED_TARGETS_AROUND_PED", () => NativeFunction.Natives.TASK_COMBAT_HATED_TARGETS_AROUND_PED(p, radius, 0)); }
        public static void Scenario(Ped p, string name) { Try("TASK_START_SCENARIO_IN_PLACE", () => NativeFunction.Natives.TASK_START_SCENARIO_IN_PLACE(p, name, 0, true)); }
        public static void Jack(Ped p, Vehicle v) { Try("TASK_ENTER_VEHICLE", () => NativeFunction.Natives.TASK_ENTER_VEHICLE(p, v, 12000, -1, 2f, 8, 0)); }
        public static void Bail(Ped p, Vehicle v) { Try("TASK_LEAVE_VEHICLE", () => NativeFunction.Natives.TASK_LEAVE_VEHICLE(p, v, 4160)); }
        public static void ChaseVehicle(Ped driver, Ped target) { Try("TASK_VEHICLE_CHASE", () => NativeFunction.Natives.TASK_VEHICLE_CHASE(driver, target)); }
        public static void ShootAt(Ped p, Vector3 at, int ms) { Try("TASK_SHOOT_AT_COORD", () => NativeFunction.Natives.TASK_SHOOT_AT_COORD(p, at.X, at.Y, at.Z, ms, FullAuto)); }
        public static void Stealth(Ped p, bool on) { Try("SET_PED_STEALTH_MOVEMENT", () => NativeFunction.Natives.SET_PED_STEALTH_MOVEMENT(p, on, "DEFAULT_ACTION")); }
        public static void Plane(Ped pilot, Vehicle plane, Vector3 to, float speed, float minAlt)
        {
            Try("TASK_PLANE_MISSION", () => NativeFunction.Natives.TASK_PLANE_MISSION(pilot, plane, 0, 0, to.X, to.Y, to.Z, 4, speed, 0f, -1f, minAlt + 400f, minAlt, false));
        }

        public static bool Armed(Ped p) { return Get("IS_PED_ARMED", () => (bool)NativeFunction.Natives.IS_PED_ARMED<bool>(p, 4), false); }

        public static int Fire(Vector3 at, int children, bool gas)
        {
            return Get("START_SCRIPT_FIRE", () => (int)NativeFunction.Natives.START_SCRIPT_FIRE<int>(at.X, at.Y, at.Z, children, gas), 0);
        }
        public static void RemoveFire(int handle) { Try("REMOVE_SCRIPT_FIRE", () => NativeFunction.Natives.REMOVE_SCRIPT_FIRE(handle)); }
        public static void StopFires(Vector3 at, float radius) { Try("STOP_FIRE_IN_RANGE", () => NativeFunction.Natives.STOP_FIRE_IN_RANGE(at.X, at.Y, at.Z, radius)); }
        public static bool ClosestFire(Vector3 near, out Vector3 pos)
        {
            Vector3 p = Vector3.Zero; bool ok = false;
            try { ok = NativeFunction.Natives.GET_CLOSEST_FIRE_POS<bool>(out p, near.X, near.Y, near.Z); }
            catch (Exception e) { Log.Once("FIREPOS", "NATIVE GET_CLOSEST_FIRE_POS ignored: " + e.Message); }
            pos = p;
            return ok && p != Vector3.Zero;
        }

        public static int FiresNear(Vector3 at, float radius) { return Get("GET_NUMBER_OF_FIRES_IN_RANGE", () => (int)NativeFunction.Natives.GET_NUMBER_OF_FIRES_IN_RANGE<int>(at.X, at.Y, at.Z, radius), 0); }

        // type: 7 car, 9 petrol pump, 17 truck, 31 tanker. Players near our hazards are shielded (Scene.Hazard).
        public static void Explosion(Vector3 at, int type, float scale, float shake)
        {
            Try("ADD_EXPLOSION", () => NativeFunction.Natives.ADD_EXPLOSION(at.X, at.Y, at.Z, type, scale, true, false, shake, false));
        }

        public static void Roads(Vector3 a, Vector3 b, bool on) { Try("SET_ROADS_IN_AREA", () => NativeFunction.Natives.SET_ROADS_IN_AREA(a.X, a.Y, a.Z, b.X, b.Y, b.Z, on, false)); }
        public static void RoadsBack(Vector3 a, Vector3 b) { Try("SET_ROADS_BACK_TO_ORIGINAL", () => NativeFunction.Natives.SET_ROADS_BACK_TO_ORIGINAL(a.X, a.Y, a.Z, b.X, b.Y, b.Z, false)); }
        public static void Alarm(string name, bool on)
        {
            if (on) Try("START_ALARM", () => NativeFunction.Natives.START_ALARM(name, false));
            else Try("STOP_ALARM", () => NativeFunction.Natives.STOP_ALARM(name, true));
        }

        public static int Hours() { return Get("GET_CLOCK_HOURS", () => (int)NativeFunction.Natives.GET_CLOCK_HOURS<int>(), 12); }
        public static float Rain() { return Get("GET_RAIN_LEVEL", () => (float)NativeFunction.Natives.GET_RAIN_LEVEL<float>(), 0f); }
        public static uint Weather() { return Get("GET_PREV_WEATHER_TYPE_HASH_NAME", () => (uint)NativeFunction.Natives.GET_PREV_WEATHER_TYPE_HASH_NAME<uint>(), 0u); }

        public static bool Node(Vector3 near, int nth, out Vector3 pos, out float heading, out int lanes)
        {
            Vector3 p = Vector3.Zero; float h = 0f; int l = 0; bool ok = false;
            try { ok = NativeFunction.Natives.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING<bool>(near.X, near.Y, near.Z, nth, out p, out h, out l, 0, 3f, 0f); }
            catch (Exception e) { Log.Once("NODE", "NATIVE GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING ignored: " + e.Message); }
            pos = p; heading = h; lanes = l;
            return ok && p != Vector3.Zero;
        }
    }

    public static class Radio
    {
        public static void Scanner(string words, Vector3 at)
        {
            try { Functions.PlayScannerAudioUsingPosition(words, at); } catch (Exception e) { Log.Once("scanner", "SCANNER " + e.Message); }
        }

        public static void Scanner(string words)
        {
            try { Functions.PlayScannerAudio(words); } catch (Exception e) { Log.Once("scanner2", "SCANNER " + e.Message); }
        }

        public static void Notify(string title, string text)
        {
            try { Game.DisplayNotification("web_lossantospolicedept", "web_lossantospolicedept", "~b~Central", title, text); }
            catch { try { Game.DisplayNotification(title + " ~n~" + text); } catch { } }
        }

        public static void Say(string text, int ms) { try { Game.DisplaySubtitle(text, ms); } catch { } }
        public static void Help(string text) { try { Game.DisplayHelp(text); } catch { } }

        public static string Where(Vector3 at)
        {
            string street = "", area = "";
            try { street = World.GetStreetName(at); } catch { }
            try { area = Functions.GetZoneAtPosition(at).RealAreaName; } catch { }
            if (string.IsNullOrEmpty(street)) return string.IsNullOrEmpty(area) ? "unknown position" : area;
            return string.IsNullOrEmpty(area) ? street : street + ", " + area;
        }

        public static string Describe(Vehicle v)
        {
            if (!v) return "unknown vehicle";
            string name = v.Model.Name ?? "vehicle";
            name = name.Length > 1 ? name.Substring(0, 1).ToUpperInvariant() + name.Substring(1).ToLowerInvariant() : name;
            System.Drawing.Color c = v.PrimaryColor;
            return name + " " + CoreRules.ColorFr(c.R, c.G, c.B);
        }
    }

    public static class Spawn
    {
        public static Model? Find(string[] models)
        {
            foreach (string n in models)
            {
                Model m = new Model(n);
                if (m.IsValid && m.IsInCdImage) return m;
            }
            return null;
        }

        public static Vehicle Car(Scene s, string[] models, Vector3 at, float heading)
        {
            Model? m = Find(models);
            if (m == null) { Log.Info("SPAWN no valid model among " + string.Join(",", models)); return null; }
            Vehicle v = new Vehicle(m.Value, at, heading);
            if (!v) return null;
            s.Add(v);
            return v;
        }

        public static Ped Person(Scene s, string[] models, Vector3 at, float heading)
        {
            Model? m = models == null ? null : Find(models);
            Ped p = m == null ? new Ped(at, heading) : new Ped(m.Value, at, heading);
            if (!p) return null;
            s.Add(p);
            p.BlockPermanentEvents = true;
            return p;
        }

        public static Ped Into(Scene s, Vehicle v, string[] models, int seat)
        {
            if (!v) return null;
            Ped p = Person(s, models, v.Position + new Vector3(0f, 0f, 3f), 0f);
            if (p) p.WarpIntoVehicle(v, seat);
            return p;
        }

        public static Vector3 OnGround(Vector3 at)
        {
            float? z = World.GetGroundZ(new Vector3(at.X, at.Y, at.Z + 60f), false, false);
            return z.HasValue ? new Vector3(at.X, at.Y, z.Value) : at;
        }

        // A lane centre with its travel heading near a point, or the next street position as a fallback.
        public static bool Road(Vector3 near, out Vector3 pos, out float heading)
        {
            int lanes;
            if (Nat.Node(near, Rnd.Int(0, 3), out pos, out heading, out lanes)) return true;
            pos = World.GetNextPositionOnStreet(near);
            Vector3 ahead = World.GetNextPositionOnStreet(pos + new Vector3(6f, 6f, 0f));
            heading = HeadingTo(pos, ahead);
            return pos != Vector3.Zero;
        }

        // Road spot between min and max metres from a point, optionally only on streets whose name passes a test.
        public static bool RoadAway(Vector3 from, float min, float max, Predicate<string> street, out Vector3 pos, out float heading)
        {
            for (int i = 0; i < 30; i++)
            {
                Vector3 probe = from.Around2D(Rnd.Range(min, max));
                Vector3 p; float h;
                if (!Road(probe, out p, out h)) continue;
                float d = p.DistanceTo2D(from);
                if (d < min * .8f || d > max * 1.25f) continue;
                if (street != null)
                {
                    string name = "";
                    try { name = World.GetStreetName(p); } catch { }
                    if (!street(name ?? "")) continue;
                }
                pos = p; heading = h;
                return true;
            }
            pos = Vector3.Zero; heading = 0f;
            return false;
        }

        public static float HeadingTo(Vector3 from, Vector3 to)
        {
            double h = Math.Atan2(-(to.X - from.X), to.Y - from.Y) * 180.0 / Math.PI;
            return (float)((h + 360.0) % 360.0);
        }
    }

    // plugins\LSPDFR\<Pack>.ini, created with its defaults the first time.
    public sealed class Ini
    {
        private readonly InitializationFile f;
        public Ini(string path)
        {
            f = new InitializationFile(path);
            try { if (!f.Exists()) f.Create(); } catch (Exception e) { Log.Info("INI " + e.Message); }
        }

        public bool Bool(string s, string k, bool d)
        {
            try { if (!f.DoesKeyExist(s, k)) f.Write(s, k, d); return f.ReadBoolean(s, k, d); } catch { return d; }
        }

        public int Int(string s, string k, int d)
        {
            try { if (!f.DoesKeyExist(s, k)) f.Write(s, k, d.ToString(CultureInfo.InvariantCulture)); return f.ReadInt32(s, k, d); } catch { return d; }
        }

        public float Float(string s, string k, float d)
        {
            try { if (!f.DoesKeyExist(s, k)) f.Write(s, k, d.ToString("0.0#", CultureInfo.InvariantCulture)); return f.ReadSingle(s, k, d); } catch { return d; }
        }

        public System.Windows.Forms.Keys Key(string s, string k, System.Windows.Forms.Keys d)
        {
            try
            {
                if (!f.DoesKeyExist(s, k)) f.Write(s, k, d.ToString());
                System.Windows.Forms.Keys r;
                return Enum.TryParse(f.ReadString(s, k, d.ToString()), true, out r) ? r : d;
            }
            catch { return d; }
        }
    }
}
