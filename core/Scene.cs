using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace CalloutCore
{
    // Everything a callout spawned or changed, undone in one place when it ends.
    public sealed class Scene
    {
        private readonly List<Entity> entities = new List<Entity>();
        private readonly List<Rage.Object> props = new List<Rage.Object>();
        private readonly List<Blip> blips = new List<Blip>();
        private readonly List<int> fires = new List<int>();
        private readonly List<Vector3[]> closedRoads = new List<Vector3[]>();
        public readonly Shield Shield = new Shield();

        public T Add<T>(T e) where T : Entity
        {
            if (e) { e.IsPersistent = true; entities.Add(e); }
            return e;
        }

        public Rage.Object Prop(string model, Vector3 at, float heading) { return Prop(new[] { model }, at, heading); }

        // First model of the list that exists in this game build.
        public Rage.Object Prop(string[] models, Vector3 at, float heading)
        {
            Model? m = Spawn.Find(models);
            if (m == null) return null;
            Rage.Object o = new Rage.Object(m.Value, at, heading);
            if (o) { o.IsPersistent = true; props.Add(o); }
            return o;
        }

        public Blip Blip(Blip b) { if (b) blips.Add(b); return b; }

        public Blip Mark(Entity e, System.Drawing.Color c, string name)
        {
            if (!e) return null;
            Blip b = Blip(e.AttachBlip());
            if (b) { b.Color = c; b.Name = name; b.Scale = .8f; }
            return b;
        }

        public Blip Area(Vector3 at, float radius, System.Drawing.Color c, string name)
        {
            Blip b = Blip(new Blip(at, radius));
            if (b) { b.Color = c; b.Alpha = .45f; b.Name = name; }
            return b;
        }

        public void Unblip(Blip b)
        {
            if (b) b.Delete();
            blips.Remove(b);
        }

        public int Fire(Vector3 at, int children, bool gas)
        {
            int h = Nat.Fire(at, children, gas);
            if (h != 0) fires.Add(h);
            return h;
        }

        // Closes the road network in a box (traffic reroutes like behind a real hard closure).
        public void CloseRoads(Vector3 center, float half)
        {
            Vector3 a = new Vector3(center.X - half, center.Y - half, center.Z - 30f), b = new Vector3(center.X + half, center.Y + half, center.Z + 30f);
            Nat.Roads(a, b, false);
            closedRoads.Add(new[] { a, b });
        }

        public void Cleanup()
        {
            foreach (Blip b in blips) { try { if (b) b.Delete(); } catch { } }
            blips.Clear();
            foreach (int f in fires) Nat.RemoveFire(f);
            fires.Clear();
            foreach (Vector3[] r in closedRoads) Nat.RoadsBack(r[0], r[1]);
            closedRoads.Clear();
            foreach (Rage.Object o in props) { try { if (o) o.Delete(); } catch { } }
            props.Clear();
            foreach (Entity e in entities) { try { if (e) e.Dismiss(); } catch { } }
            entities.Clear();
            Shield.Release();
        }
    }

    // House rule "nothing a mod adds can kill me": while the player is near one of our fires or explosions,
    // the player and their car are fire- and explosion-proof. Only proofs we set are cleared. Gunfire is untouched.
    public sealed class Shield
    {
        private static readonly PropertyInfo FireProof = typeof(Entity).GetProperty("IsFireProof");
        private Ped ped;
        private Vehicle car;

        public void Update(bool nearHazard)
        {
            Ped me = Game.LocalPlayer.Character;
            Vehicle mine = me && me.IsInAnyVehicle(false) ? me.CurrentVehicle : null;
            if (!nearHazard) { Release(); return; }
            if (ped != me) { Set(ped, false); ped = me; Set(ped, true); }
            if (car != mine) { Set(car, false); car = mine; Set(car, true); }
        }

        public void Release()
        {
            Set(ped, false); Set(car, false);
            ped = null; car = null;
        }

        private static void Set(Entity e, bool on)
        {
            if (e == null || !e) return;
            try
            {
                e.IsExplosionProof = on;
                if (FireProof != null) FireProof.SetValue(e, on, null);
            }
            catch (Exception ex) { Log.Once("shield", "SHIELD " + ex.Message); }
        }
    }

    // Base of every callout: crash-proof Process, End key, global timeout, single cleanup path.
    public abstract class RealCallout : Callout
    {
        protected readonly Scene Scene = new Scene();
        protected uint Started;
        protected int TimeoutMs = 25 * 60000;
        protected Keys Interact = Keys.Y;
        protected Vector3 HazardAt = Vector3.Zero;
        protected float HazardRadius;
        private bool ending;

        protected static Ped Me { get { return Game.LocalPlayer.Character; } }
        protected int Elapsed { get { return (int)(Game.GameTime - Started); } }

        public override bool OnCalloutAccepted()
        {
            Started = Game.GameTime;
            bool ok = false;
            try { ok = Accept(); }
            catch (Exception e) { Log.Info("ACCEPT_ERROR " + GetType().Name + " " + e); }
            if (!ok)
            {
                Scene.Cleanup();
                Radio.Notify("Call cancelled", "The situation changed before you arrived.");
                return false;
            }
            return base.OnCalloutAccepted();
        }

        public override void OnCalloutNotAccepted()
        {
            Scene.Cleanup();
            base.OnCalloutNotAccepted();
        }

        public override void Process()
        {
            base.Process();
            if (ending) return;
            try
            {
                if (Game.IsKeyDown(Keys.End)) { Finish(null); return; }
                if (Elapsed > TimeoutMs) { Finish("End of call: handed over to the day units."); return; }
                Ped me = Me;
                Scene.Shield.Update(HazardRadius > 0f && me && me.DistanceTo(HazardAt) < HazardRadius);
                Tick();
            }
            catch (Exception e)
            {
                Log.Info("TICK_ERROR " + GetType().Name + " " + e);
                Finish("Call interrupted (plugin error, see RagePluginHook.log).");
            }
        }

        // Ends the callout once, with an optional radio report.
        protected void Finish(string report)
        {
            if (ending) return;
            ending = true;
            if (!string.IsNullOrEmpty(report)) Radio.Notify("Report", report);
            Radio.Scanner("REPORT_RESPONSE_COPY_0" + Rnd.Int(1, 5));
            End();
        }

        public override void End()
        {
            ending = true;
            try { Cleanup(); } catch (Exception e) { Log.Info("CLEANUP " + e.Message); }
            try { Scene.Cleanup(); } catch (Exception e) { Log.Info("SCENE " + e.Message); }
            base.End();
        }

        protected abstract bool Accept();
        protected abstract void Tick();
        protected virtual void Cleanup() { }

        protected static bool Alive(Ped p) { return p && p.IsAlive; }
        protected static bool Free(Ped p) { return Alive(p) && !LSPD_First_Response.Mod.API.Functions.IsPedArrested(p) && !p.IsCuffed; }

        // True once per press-and-hold of the interact key long enough (rescues, evacuations).
        private uint holdSince;
        protected bool Held(int ms)
        {
            if (!Game.IsKeyDownRightNow(Interact)) { holdSince = 0; return false; }
            if (holdSince == 0) holdSince = Game.GameTime;
            if (Game.GameTime - holdSince < ms) return false;
            holdSince = 0;
            return true;
        }
    }
}
