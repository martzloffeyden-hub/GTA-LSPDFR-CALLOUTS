using System;
using System.Collections.Generic;
using LSPD_First_Response;
using LSPD_First_Response.Mod.API;
using Rage;

namespace CalloutCore
{
    // LSPDFR runs the pursuit; this layer adds what real suspects do to stay free:
    // carjacking after a bail-out, killing the lights at night, nitrous bursts on straights,
    // gunmen in the back seats who keep shooting, an escort that rams, plus dispatch updates and air support.
    public sealed class PursuitBrain
    {
        private sealed class Suspect
        {
            public Ped Ped;
            public uint JackStarted, LastNitro;
            public int Jacks;
            public Vehicle JackTarget;
            public bool LightsOff, Shooter, Joined;
            public float LastHeading;
        }

        private readonly List<Suspect> suspects = new List<Suspect>();
        private readonly PursuitProfile profile;
        private LHandle handle;
        private uint started, nextUpdate, nextRadio, nextShooterTask, nextRam;
        private bool airCalled;
        public Ped Rammer;   // escort driver allowed to ram the player (null = none)

        public PursuitBrain(PursuitProfile p) { profile = p; }

        public bool Started { get { return handle != null; } }
        public bool Running { get { try { return handle != null && Functions.IsPursuitStillRunning(handle); } catch { return false; } } }
        public int Seconds { get { return Started ? (int)(Game.GameTime - started) / 1000 : 0; } }

        // Peds registered with Add() before Start() join the pursuit when it starts.
        public void Start()
        {
            if (handle != null) return;
            handle = Functions.CreatePursuit();
            started = Game.GameTime;
            foreach (Suspect s in suspects) Join(s);
            Functions.SetPursuitIsActiveForPlayer(handle, true);
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " CRIME_SUSPECT_ON_THE_RUN_0" + Rnd.Int(1, 4) + " UNITS_RESPOND_CODE_03_01");
        }

        public void Start(IEnumerable<Ped> peds)
        {
            foreach (Ped p in peds) Add(p, false);
            Start();
        }

        // shooter = passenger kept out of LSPDFR's flee AI so it keeps firing from the car (drive-by).
        public void Add(Ped p, bool shooter)
        {
            if (!p || !p.IsAlive) return;
            Suspect s = suspects.Find(x => x.Ped == p);
            if (s == null) { s = new Suspect { Ped = p, LastHeading = p.Heading }; suspects.Add(s); }
            s.Shooter |= shooter;
            if (handle != null) Join(s);
        }

        private void Join(Suspect s)
        {
            Ped p = s.Ped;
            if (s.Joined || !p || !p.IsAlive) return;
            s.Joined = true;
            Functions.AddPedToPursuit(handle, p);
            Tune(p);
            if (s.Shooter) { Functions.SetPursuitDisableAIForPed(p, true); Nat.CombatAttr(p, 2, true); Nat.CombatAttr(p, 46, true); }
        }

        private void Tune(Ped p)
        {
            try
            {
                PedPursuitAttributes a = Functions.GetPedPursuitAttributes(p);
                a.MaxDrivingSpeed = profile.MaxSpeed;
                a.MinDrivingSpeed = profile.MinSpeed;
                a.HandlingAbility = profile.Handling;
                a.HandlingAbilityTurns = profile.Turns;
                a.SurrenderChanceTireBurst = profile.SurrenderTire;
                a.SurrenderChanceTireBurstAndCrashed = profile.SurrenderTireCrash;
                a.SurrenderChancePitted = profile.SurrenderPit;
                a.SurrenderChancePittedAndCrashed = profile.SurrenderPitCrash;
                a.SurrenderChancePittedAndSlowedDown = profile.SurrenderPitSlow;
                a.SurrenderChanceCarBadlyDamaged = profile.SurrenderBadDamage;
                a.BurstTireSurrenderMult = profile.BurstTireMult;
                a.AverageSurrenderTime = profile.AvgSurrenderMs;
                a.AverageBurstTireSurrenderTime = profile.AvgBurstTireSurrenderMs;
                Functions.SetPedResistanceChance(p, profile.Resistance);
            }
            catch (Exception e) { Log.Once("tune", "PURSUIT_ATTR " + e.Message); }
            Nat.Driver(p, Math.Min(1f, profile.Handling + .05f), .85f);
            Nat.ConfigFlag(p, 32, false);   // stays in the seat in a crash (no windscreen ejection)
        }

        public int Count(Func<Ped, bool> test)
        {
            int n = 0;
            foreach (Suspect s in suspects) if (s.Ped && test(s.Ped)) n++;
            return n;
        }

        public bool AnyFree
        {
            get
            {
                foreach (Suspect s in suspects)
                    if (s.Ped && s.Ped.IsAlive && !Functions.IsPedArrested(s.Ped) && !s.Ped.IsCuffed) return true;
                return false;
            }
        }

        public void Update()
        {
            if (handle == null || Game.GameTime < nextUpdate) return;
            nextUpdate = Game.GameTime + 400;
            Ped me = Game.LocalPlayer.Character;
            if (!me) return;
            bool night = CoreRules.Night(Nat.Hours());
            Suspect lead = null;
            float leadDist = float.MaxValue;
            foreach (Suspect s in suspects)
            {
                Ped p = s.Ped;
                if (!p || !p.IsAlive || Functions.IsPedArrested(p) || p.IsCuffed) continue;
                float d = p.DistanceTo(me);
                if (d < leadDist && !s.Shooter) { lead = s; leadDist = d; }
                if (s.Shooter) { Shoot(s, me); continue; }
                if (p.IsInAnyVehicle(false)) Drive(s, me, d, night);
                else OnFoot(s, me, d);
            }
            if (Game.GameTime >= nextShooterTask) nextShooterTask = Game.GameTime + 6000;   // gunmen re-aim every 6 s
            Ram(me);
            if (!airCalled && profile.AirUnit && Seconds > 45)
            {
                airCalled = true;
                try { Functions.RequestBackup(me.Position, EBackupResponseType.Pursuit, EBackupUnitType.AirUnit); Radio.Notify("Air 1", "Helicopter on its way, thermal camera active."); }
                catch (Exception e) { Log.Once("air", "AIR " + e.Message); }
            }
            if (lead != null && Game.GameTime >= nextRadio) { nextRadio = Game.GameTime + 28000; Report(lead, leadDist); }
        }

        private void Drive(Suspect s, Ped me, float dist, bool night)
        {
            Vehicle v = s.Ped.CurrentVehicle;
            if (!v || v.Driver != s.Ped) return;
            float speed = v.Speed;
            int mode = profile.LightsOffAtNight ? CoreRules.LightsMode(night, dist, s.LightsOff) : -1;
            if (mode >= 0) { Nat.Lights(v, mode); s.LightsOff = mode == 1; }
            float h = v.Heading, delta = CoreRules.HeadingDelta(s.LastHeading, h);
            s.LastHeading = h;
            if (profile.Nitro && CoreRules.Nitro(speed, delta, (int)(Game.GameTime - s.LastNitro)))
            {
                s.LastNitro = Game.GameTime;
                Nat.ForwardSpeed(v, Math.Min(speed + 7f, profile.MaxSpeed + 6f));
            }
        }

        // On foot after a bail-out: grab the nearest civilian car if no officer is close.
        private void OnFoot(Suspect s, Ped me, float dist)
        {
            Ped p = s.Ped;
            if (s.JackTarget != null)
            {
                bool done = p.IsInAnyVehicle(false);
                if (done || Game.GameTime - s.JackStarted > 9000 || dist < 6f || !s.JackTarget)
                {
                    Functions.SetPursuitDisableAIForPed(p, false);
                    if (done)
                    {
                        s.Jacks++;
                        Vehicle v = p.CurrentVehicle;
                        if (v) { v.IsStolen = true; Radio.Notify("Vehicle theft", "The suspect carjacks a motorist and drives off in a " + Radio.Describe(v) + "."); }
                        Radio.Scanner("CRIME_GRAND_THEFT_AUTO_0" + Rnd.Int(1, 5));
                    }
                    s.JackTarget = null;
                }
                return;
            }
            if (s.Jacks >= profile.MaxCarjacks || dist < 16f) return;
            Vehicle best = null; float bestD = 28f;
            foreach (Vehicle v in World.GetAllVehicles())
            {
                if (!v || !v.IsDriveable || v.IsPoliceVehicle) continue;
                float d = v.DistanceTo(p);
                if (d >= bestD) continue;
                Ped drv = v.Driver;
                if (drv && (drv.IsPlayer || Functions.IsPedACop(drv))) continue;
                best = v; bestD = d;
            }
            if (best == null || !CoreRules.MayCarjack(s.Jacks, profile.MaxCarjacks, dist, bestD)) return;
            Functions.SetPursuitDisableAIForPed(p, true);
            Nat.Jack(p, best);
            s.JackTarget = best;
            s.JackStarted = Game.GameTime;
        }

        private void Shoot(Suspect s, Ped me)
        {
            Ped p = s.Ped;
            if (p.Health < 125 && Rnd.Chance(.5))   // badly hit: gives up, LSPDFR handles the arrest
            {
                s.Shooter = false;
                Functions.SetPursuitDisableAIForPed(p, false);
                p.Tasks.PutHandsUp(-1, me);
                return;
            }
            if (Game.GameTime < nextShooterTask) return;
            if (p.DistanceTo(me) < 140f) Nat.CombatPed(p, me);
        }

        private void Ram(Ped me)
        {
            if (Rammer == null || !Rammer || !Rammer.IsAlive || !Rammer.IsInAnyVehicle(false) || Game.GameTime < nextRam) return;
            bool playerDriving = me.IsInAnyVehicle(false);
            float d = Rammer.DistanceTo(me);
            if (playerDriving && d < 60f && d > 8f)
            {
                nextRam = Game.GameTime + 22000;
                Functions.SetPursuitDisableAIForPed(Rammer, true);
                Rammer.Tasks.ChaseWithGroundVehicle(me);
                Ped r = Rammer;
                GameFiber.StartNew(delegate
                {
                    GameFiber.Sleep(6500);
                    try { if (r && r.IsAlive) Functions.SetPursuitDisableAIForPed(r, false); } catch { }
                }, "PursuitRamRelease");
                Radio.Say("~r~The escort vehicle is trying to ram you!", 3500);
            }
        }

        private void Report(Suspect s, float dist)
        {
            Ped p = s.Ped;
            if (dist > 450f)
            {
                Radio.Scanner("ALL_UNITS_ATTEMPT_TO_REAQUIRE_01");
                Radio.Notify("Contact lost", "Last known position: " + Radio.Where(p.Position) + ".");
                return;
            }
            Vehicle v = p.IsInAnyVehicle(false) ? p.CurrentVehicle : null;
            string what = v ? Radio.Describe(v) + ", " + CoreRules.Kmh(v.Speed) + " km/h" : "on foot";
            Radio.Notify("Pursuit point", "Suspect " + what + ", heading " + CoreRules.CompassFr(p.Heading) + " on " + Radio.Where(p.Position) + ".");
        }

        public void Stop()
        {
            if (handle != null) { try { if (Functions.IsPursuitStillRunning(handle)) Functions.ForceEndPursuit(handle); } catch { } }
            foreach (Suspect s in suspects) { try { if (s.Ped && s.Ped.IsAlive) Functions.SetPursuitDisableAIForPed(s.Ped, false); } catch { } }
        }
    }
}
