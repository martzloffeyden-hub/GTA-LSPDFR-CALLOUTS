using System.Collections.Generic;
using System.Drawing;
using CalloutCore;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace LSMajorIncident
{
    // A fuel tanker jackknifed after a collision; a pool fire under the trailer heats the shell.
    // Shell temperature climbs with the fire and falls under the hoses: at 100 % the tank fails (BLEVE).
    // You evacuate onlookers (Y near them), pull the unconscious driver out of the cab (hold Y 4 s),
    // keep the perimeter closed until two engines knock the fire down. Nothing here can hurt the player.
    [CalloutInfo("[Major Incident] Burning tanker truck - risk of explosion", CalloutProbability.Low)]
    public sealed class TankerFire : RealCallout
    {
        private static readonly string[] Onlookers = { "a_m_y_hipster_01", "a_f_y_tourist_02", "a_m_m_salton_01", "a_f_y_eastsa_03", "a_m_y_genstreet_01", "a_m_m_hillbilly_01" };

        private Vector3 at; private float heading;
        private Vehicle cab, trailer, car;
        private Ped driver;
        private readonly List<Ped> crowd = new List<Ped>();
        private readonly List<Ped> evacuated = new List<Ped>();
        private readonly List<Vector3> fires = new List<Vector3>();
        private readonly List<Unit> units = new List<Unit>();
        private readonly FireCrew fireCrew = new FireCrew();
        private float heat = 35f, maxHeat = 35f;
        private uint lastTick, nextHud, calmSince;
        private bool exploded, driverSaved, onScene;

        public override bool OnBeforeCalloutDisplayed()
        {
            if (!Spawn.RoadAway(Me.Position, 600f, 1300f, s => s.Contains("Fwy") || s.Contains("Hwy") || s.Contains("Ave") || s.Contains("Blvd"), out at, out heading)) return false;
            CalloutPosition = at;
            ShowCalloutAreaBlipBeforeAccepting(at, 100f);
            AddMinimumDistanceCheck(400f, at);
            CalloutMessage = "Burning tanker truck - hazardous materials";
            CalloutAdvisory = "30,000 L gasoline tanker (UN 1203). Risk of explosion. 250 m perimeter.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " CITIZENS_REPORT_0" + Rnd.Int(1, 5) + " CRIME_AMBULANCE_REQUESTED_0" + Rnd.Int(1, 4) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_03_0" + Rnd.Int(1, 3), at);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            cab = Spawn.Car(Scene, new[] { "phantom", "packer", "hauler" }, at, heading);
            if (!cab) return false;
            Vector3 back = MathHelper.ConvertHeadingToDirection(heading) * -9f;
            trailer = Spawn.Car(Scene, new[] { "tanker", "tanker2" }, Spawn.OnGround(at + back), heading + 55f);   // jackknifed
            if (!trailer) return false;
            Nat.Ground(cab); Nat.Ground(trailer);
            cab.Deform(new Vector3(0f, 2.5f, 0f), 2.5f, 350f);
            cab.EngineHealth = 50f;
            car = Spawn.Car(Scene, new[] { "asterope", "premier", "primo", "fugitive" }, Spawn.OnGround(trailer.RightPosition + (trailer.RightPosition - trailer.Position)), heading + 140f);
            if (car) { Nat.Ground(car); car.Deform(new Vector3(0f, 2f, 0f), 2.5f, 400f); car.EngineHealth = -100f; }
            driver = Spawn.Into(Scene, cab, new[] { "s_m_m_trucker_01" }, -1);
            if (driver) driver.Health = 125;
            for (int i = 0; i < 5; i++)
            {
                Vector3 f = trailer.Position + new Vector3(Rnd.Range(-5f, 5f), Rnd.Range(-5f, 5f), -.8f);
                fires.Add(f);
                Scene.Fire(f, 20, true);
            }
            for (int i = 0; i < 7; i++)
            {
                Ped c = Spawn.Person(Scene, Onlookers, Spawn.OnGround(at.Around2D(25f, 45f)), Rnd.Range(0f, 360f));
                if (!c) continue;
                c.Face(trailer);
                Nat.Scenario(c, i % 2 == 0 ? "WORLD_HUMAN_MOBILE_FILM_SHOCKING" : "WORLD_HUMAN_STAND_MOBILE");
                crowd.Add(c);
            }
            Scene.CloseRoads(at, 160f);
            HazardAt = at; HazardRadius = 140f;
            Scene.Area(at, 120f, Color.Red, "HAZMAT zone");
            units.Add(Responders.Dispatch(Scene, true, at, 600f, 900f));
            units.Add(Responders.Dispatch(Scene, true, at, 800f, 1200f));
            units.RemoveAll(u => u == null);
            lastTick = Game.GameTime;
            Radio.Notify("HAZMAT", "Burning gasoline tanker, driver unconscious in the cab. 2 fire engines on their way. Evacuate onlookers (Y).");
            return true;
        }

        protected override void Tick()
        {
            Ped me = Me;
            float dt = (Game.GameTime - lastTick) / 1000f;
            lastTick = Game.GameTime;
            foreach (Unit u in units) if (Responders.Arrive(u, me)) fireCrew.Join(u);
            fireCrew.Update(fires);
            if (exploded) { if (Elapsed > 0 && Game.GameTime > calmSince) Finish(Report()); return; }
            int burning = trailer ? Nat.FiresNear(trailer.Position, 14f) : 0;
            heat = IncidentRules.Heat(heat, burning, fireCrew.Spraying, dt);
            if (heat > maxHeat) maxHeat = heat;
            Vector3 spread;   // fire that crept away from the first targets: send the crews to it
            if (fires.Count == 0 && burning > 0 && trailer && Nat.ClosestFire(trailer.Position, out spread) && spread.DistanceTo(trailer.Position) < 20f) fires.Add(spread);
            if (!onScene && me.DistanceTo(at) < 120f) { onScene = true; Radio.Say("Safety perimeter: ~y~Y~s~ near an onlooker to evacuate them, ~y~hold Y~s~ at the cab to get the driver out.", 8000); }
            if (onScene) { Evacuate(me); SaveDriver(me); }
            if (Game.GameTime >= nextHud && onScene) { nextHud = Game.GameTime + 1000; Radio.Help("Tank temperature ~" + (heat > 75 ? "r" : (heat > 50 ? "o" : "g")) + "~" + (int)heat + " %~s~  Fires: " + burning + "  Hoses: " + fireCrew.Spraying); }
            if (IncidentRules.Bleve(heat)) { Bleve(); return; }
            if (burning == 0 && fires.Count == 0 && heat < 60f)
            {
                if (calmSince == 0) calmSince = Game.GameTime + 10000;
                else if (Game.GameTime > calmSince) Finish(Report());
            }
            else calmSince = 0;
        }

        private void Evacuate(Ped me)
        {
            if (!Game.IsKeyDown(Interact)) return;
            foreach (Ped c in crowd)
            {
                if (!Alive(c) || evacuated.Contains(c) || me.DistanceTo(c) > 12f) continue;
                c.Tasks.ClearImmediately();
                c.Tasks.Flee(trailer ? trailer.Position : at, 260f, -1);
                evacuated.Add(c);
                Radio.Say("~b~You~s~: Police! Move away, it could explode!", 2500);
                return;
            }
        }

        private void SaveDriver(Ped me)
        {
            if (driverSaved || !Alive(driver) || !cab || me.DistanceTo(cab) > 4f) return;
            Radio.Help("~y~Hold Y~s~ to pull the driver out of the cab.");
            if (!Held(4000)) return;
            driverSaved = true;
            driver.Tasks.ClearImmediately();
            driver.Position = Spawn.OnGround(me.Position + me.ForwardVector * -2f);
            driver.Tasks.PlayAnimation("combat@damage@writhe", "writhe_loop", 1f, (AnimationFlags)1);
            Radio.Say("Driver pulled out, second-degree burns. Move them away from the fire.", 4000);
        }

        // Boiling-liquid expanding-vapour explosion: fireball, flying debris, fire spread. NPCs only.
        private void Bleve()
        {
            exploded = true;
            Vector3 p = trailer ? trailer.Position : at;
            Nat.Explosion(p, 31, 2.5f, 1.5f);
            Nat.Explosion(p + new Vector3(4f, 0f, 1f), 7, 1.5f, 1f);
            Nat.Explosion(p + new Vector3(-4f, 2f, 1f), 9, 1.5f, 1f);
            if (trailer) trailer.Explode(false);
            if (cab) cab.Explode(false);
            for (int i = 0; i < 6; i++) Scene.Fire(p.Around2D(6f, 18f), 25, true);
            calmSince = Game.GameTime + 60000;
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " CRIME_OFFICER_IN_NEED_OF_ASSISTANCE_0" + Rnd.Int(1, 5) + " CRIME_AMBULANCE_REQUESTED_0" + Rnd.Int(1, 4));
            Radio.Say("~r~BLEVE! The tank exploded.", 5000);
        }

        private string Report()
        {
            int hurt = 0;
            foreach (Ped c in crowd) if (c && (c.IsDead || c.Health < 150)) hurt++;
            string drv = !driver ? "unknown" : (driver.IsDead ? "deceased" : (driverSaved ? "pulled out by you" : "taken in charge"));
            return (exploded ? "BLEVE of the tank. " : "Fire under control before the tank ruptured. ")
                + "Onlookers evacuated: " + evacuated.Count + "/" + crowd.Count + ", casualties among them: " + hurt + ". Chauffeur : " + drv
                + ". Maximum temperature reached: " + (exploded ? 100 : (int)maxHeat) + " %. Cleanup handed to the HAZMAT unit.";
        }
    }
}
