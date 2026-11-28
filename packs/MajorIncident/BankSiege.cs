using System.Collections.Generic;
using System.Drawing;
using CalloutCore;
using LSPD_First_Response;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using Rage;

namespace LSMajorIncident
{
    // Silent alarm at a Fleeca branch: three robbers trapped inside with hostages. You run the perimeter.
    // Tension (0-100) rises with sirens, officers in their face and drawn weapons, falls with every call (Y).
    // Low tension: hostages walk out one by one, then the crew surrenders. Too high: they shoot it out or break
    // out in their van with a hostage (pursuit with a life in the back seat). Hold Y 3 s to send SWAT in.
    [CalloutInfo("[Major Incident] Hostage siege at a bank", CalloutProbability.Low)]
    public sealed class BankSiege : RealCallout
    {
        private static readonly Vector3[] Banks =
        {
            new Vector3(150.266f, -1040.203f, 29.374f), new Vector3(314.187f, -278.621f, 54.170f), new Vector3(-351.534f, -49.529f, 49.042f),
            new Vector3(-1212.980f, -330.841f, 37.787f), new Vector3(-2962.582f, 482.627f, 15.703f), new Vector3(1175.064f, 2706.643f, 38.094f)
        };
        private static readonly string[] Robbers = { "mp_g_m_pros_01" };
        private static readonly string[] Staff = { "a_f_y_business_01", "a_m_y_business_02", "a_f_y_business_04", "a_m_m_business_01", "a_f_m_business_02" };

        private Vector3 bank, street;
        private readonly List<Ped> robbers = new List<Ped>();
        private readonly List<Ped> hostages = new List<Ped>();
        private readonly List<Ped> released = new List<Ped>();
        private readonly List<Ped> swat = new List<Ped>();
        private Vehicle van;
        private RelationshipGroup crew;
        private float tension = 55f;
        private int talks;
        private uint lastTick, nextMove, nextHud;
        private bool perimeter, resolved, swatSent;
        private string outcome = "";
        private PursuitBrain breakout;

        public override bool OnBeforeCalloutDisplayed()
        {
            Ped me = Me;
            bank = Banks[0];
            foreach (Vector3 b in Banks) if (me.DistanceTo(b) < me.DistanceTo(bank) && me.DistanceTo(b) > 300f) bank = b;
            if (me.DistanceTo(bank) < 300f) return false;
            CalloutPosition = bank;
            ShowCalloutAreaBlipBeforeAccepting(bank, 60f);
            AddMinimumDistanceCheck(250f, bank);
            CalloutMessage = "Silent alarm - robbery in progress, hostages";
            CalloutAdvisory = "3 armed suspects holed up with employees. A quiet approach without sirens is recommended.";
            Radio.Scanner("ATTENTION_ALL_UNITS_0" + Rnd.Int(1, 6) + " WE_HAVE_0" + Rnd.Int(1, 3) + " CRIME_ROBBERY_0" + Rnd.Int(1, 5) + " IN_OR_ON_POSITION UNITS_RESPOND_CODE_02_0" + Rnd.Int(1, 3), bank);
            return base.OnBeforeCalloutDisplayed();
        }

        protected override bool Accept()
        {
            crew = new RelationshipGroup("SIEGE_CREW");
            Game.SetRelationshipBetweenRelationshipGroups(crew, RelationshipGroup.Cop, (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups(RelationshipGroup.Cop, crew, (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups(crew, "PLAYER", (Relationship)5);
            Game.SetRelationshipBetweenRelationshipGroups("PLAYER", crew, (Relationship)5);
            for (int i = 0; i < 3; i++)
            {
                Ped r = Spawn.Person(Scene, Robbers, bank + new Vector3(Rnd.Range(-2f, 2f), Rnd.Range(-2f, 2f), 0f), Rnd.Range(0f, 360f));
                if (!r) continue;
                r.RelationshipGroup = crew;
                r.Armor = 100; r.Accuracy = 30; r.KeepTasks = true;
                r.Inventory.GiveNewWeapon(i == 0 ? "WEAPON_CARBINERIFLE" : (i == 1 ? "WEAPON_SMG" : "WEAPON_PUMPSHOTGUN"), 500, true);
                Nat.Combat(r, 2, 0, 1);
                robbers.Add(r);
            }
            for (int i = 0; i < 4; i++)
            {
                Ped h = Spawn.Person(Scene, Staff, bank + new Vector3(Rnd.Range(-3f, 3f), Rnd.Range(-3f, 3f), 0f), Rnd.Range(0f, 360f));
                if (!h) continue;
                h.Tasks.PlayAnimation("random@arrests@busted", "idle_a", 1f, (AnimationFlags)1);
                hostages.Add(h);
            }
            if (robbers.Count < 2 || hostages.Count < 2) return false;
            street = World.GetNextPositionOnStreet(bank);
            van = Spawn.Car(Scene, new[] { "burrito3", "speedo", "rumpo" }, street, Spawn.HeadingTo(street, World.GetNextPositionOnStreet(street + new Vector3(8f, 8f, 0f))));
            if (van) van.IsEngineOn = true;
            Blip b = Scene.Area(bank, 45f, Color.Red, "Hostage situation");
            if (b) b.IsRouteEnabled = true;
            Radio.Notify("Hostage situation", "Banque Fleeca, " + Radio.Where(bank) + ". " + hostages.Count + " employees held. Set up a perimeter and open contact.");
            lastTick = Game.GameTime;
            return true;
        }

        protected override void Tick()
        {
            Ped me = Me;
            float dt = (Game.GameTime - lastTick) / 1000f;
            lastTick = Game.GameTime;
            if (breakout != null) { breakout.Update(); if (!breakout.AnyFree || !breakout.Running) Finish(Report()); return; }
            if (resolved) { if (!AnyRobberFree()) Finish(Report()); return; }
            if (!perimeter)
            {
                if (me.DistanceTo(bank) < 90f) { perimeter = true; nextMove = Game.GameTime + 30000; Radio.Say("Perimeter set. ~y~Y~s~: call the robbers. ~y~Hold Y 3 s~s~: SWAT assault.", 8000); }
                else return;
            }
            Vehicle mine = me.IsInAnyVehicle(false) ? me.CurrentVehicle : null;
            bool sirens = mine && mine.IsSirenOn && !mine.IsSirenSilent && me.DistanceTo(bank) < 120f;
            bool close = me.DistanceTo(bank) < 25f;
            tension = IncidentRules.Tension(tension, dt, sirens, close, Nat.Armed(me), swatSent);
            if (Held(3000) && !swatSent) { Assault(me); return; }
            if (Game.IsKeyDown(Interact) && !swatSent) Talk();
            if (Game.GameTime >= nextHud) { nextHud = Game.GameTime + 1000; Radio.Help("Tension ~" + (tension > 70 ? "r" : (tension > 40 ? "o" : "g")) + "~" + (int)tension + " %~s~  Hostages: " + hostages.Count + "~n~~y~Y~s~ negotiate  ~y~Hold Y~s~ assault"); }
            if (Game.GameTime >= nextMove)
            {
                nextMove = Game.GameTime + 20000;
                SiegeMove m = IncidentRules.Next(tension, hostages.Count, Elapsed / 1000, Rnd.R.NextDouble());
                switch (m)
                {
                    case SiegeMove.ReleaseHostage: Release(me); break;
                    case SiegeMove.Surrender: Surrender(me); break;
                    case SiegeMove.Breakout: Breakout(); break;
                    case SiegeMove.Firefight: Firefight(); break;
                }
            }
        }

        private static readonly string[] Lines =
        {
            "~b~You~s~: Nobody has been hurt. Let's keep it that way. What do you need?",
            "~b~You~s~: Let the employees go, they have nothing to do with this.",
            "~b~You~s~: I'm having water brought to you. Show me your good faith.",
            "~b~You~s~: SWAT is on standby, nothing moves while we talk.",
            "~b~You~s~: Come out unarmed, hands up, and everybody goes home."
        };

        private void Talk()
        {
            float before = tension;
            tension = IncidentRules.Talk(tension, talks, Rnd.R.NextDouble());
            Radio.Say(Lines[talks % Lines.Length] + (tension > before ? "~n~~r~They hang up screaming." : "~n~~g~The tone calms down."), 5000);
            talks++;
        }

        private void Release(Ped me)
        {
            Ped h = hostages[0];
            hostages.RemoveAt(0);
            if (!Alive(h)) return;
            h.Tasks.ClearImmediately();
            h.Tasks.FollowNavigationMeshToPosition(street, 0f, 2.5f, 2f);
            released.Add(h);
            Scene.Mark(h, Color.Green, "Hostage released");
            Radio.Say("~g~A hostage walks out, hands up.~s~ Take charge of them.", 5000);
        }

        private void Surrender(Ped me)
        {
            resolved = true;
            outcome = "negotiated surrender";
            foreach (Ped r in robbers)
            {
                if (!Free(r)) continue;
                r.Tasks.ClearImmediately();
                r.Inventory.GiveNewWeapon("WEAPON_UNARMED", 1, true);
                r.Tasks.FollowNavigationMeshToPosition(street, 0f, 1.2f, 3f);
                Scene.Mark(r, Color.Red, "Suspect surrenders");
            }
            GameFiber.StartNew(delegate
            {
                GameFiber.Sleep(9000);
                foreach (Ped r in robbers) if (Free(r)) r.Tasks.PutHandsUp(-1, Me);
            }, "SiegeSurrender");
            foreach (Ped h in hostages) if (Alive(h)) { h.Tasks.ClearImmediately(); h.Tasks.FollowNavigationMeshToPosition(street, 0f, 2.5f, 4f); }
            Radio.Say("~g~They come out with their hands up.~s~ Proceed with the arrests.", 6000);
        }

        // Two robbers drag a hostage to the van; the third covers them.
        private void Breakout()
        {
            resolved = true;
            if (!van || hostages.Count == 0) { Firefight(); return; }
            outcome = "escape with hostage";
            Ped hostage = hostages[0];
            breakout = new PursuitBrain(new PursuitProfile { MaxSpeed = 48f, Resistance = 1f, SurrenderBadDamage = .35f, SurrenderTire = .2f, MaxCarjacks = 0, LightsOffAtNight = false });
            int seat = -1;
            foreach (Ped r in robbers)
            {
                if (!Free(r)) continue;
                if (seat <= 0) { r.Tasks.ClearImmediately(); r.WarpIntoVehicle(van, seat); breakout.Add(r, seat == 0); seat++; }
                else Nat.CombatAround(r, 60f);
            }
            if (Alive(hostage)) { hostage.Tasks.ClearImmediately(); hostage.WarpIntoVehicle(van, 1); }
            foreach (Ped h in hostages) if (h != hostage && Alive(h)) h.Tasks.Cower(-1);
            breakout.Start();
            Scene.Mark(van, Color.Red, "Robbers' van (hostage on board)");
            Radio.Say("~r~They are forcing their way out with a hostage!~s~ Watch your shots.", 6000);
        }

        private void Firefight()
        {
            resolved = true;
            outcome = "exchange of fire";
            foreach (Ped r in robbers) if (Free(r)) Nat.CombatAround(r, 80f);
            foreach (Ped h in hostages) if (Alive(h)) h.Tasks.Cower(-1);
            Radio.Scanner("OFFICERS_REPORT_0" + Rnd.Int(1, 4) + " CRIME_SHOTS_FIRED_AT_AN_OFFICER_0" + Rnd.Int(1, 4) + " UNITS_RESPOND_CODE_99_0" + Rnd.Int(1, 4));
            try { Functions.RequestBackup(bank, EBackupResponseType.Code3, EBackupUnitType.SwatTeam); } catch { }
        }

        // Entry team of four through the front, robbers fight back, hostages hit the floor.
        private void Assault(Ped me)
        {
            swatSent = true;
            resolved = true;
            outcome = "SWAT assault";
            Radio.Scanner("ATTENTION_ALL_SWAT_UNITS_0" + Rnd.Int(1, 3) + " UNITS_RESPOND_CODE_99_0" + Rnd.Int(1, 4));
            for (int i = 0; i < 4; i++)
            {
                Ped s = Spawn.Person(Scene, new[] { "s_m_y_swat_01" }, street.Around2D(3f + i), Spawn.HeadingTo(street, bank));
                if (!s) continue;
                Functions.SetPedAsCop(s);
                s.Inventory.GiveNewWeapon("WEAPON_CARBINERIFLE", 600, true);
                s.Armor = 100; s.Accuracy = 60;
                Nat.Combat(s, 2, 0, 2);
                Ped target = robbers.Find(x => Free(x));
                if (target != null) s.Tasks.FightAgainst(target);
                swat.Add(s);
            }
            foreach (Ped r in robbers) if (Free(r)) Nat.CombatAround(r, 60f);
            foreach (Ped h in hostages) if (Alive(h)) h.Tasks.Cower(-1);
            Radio.Say("~b~SWAT~s~: dynamic entry, here we go!", 4000);
        }

        private bool AnyRobberFree()
        {
            foreach (Ped r in robbers) if (Free(r)) return true;
            return false;
        }

        private string Report()
        {
            int caught = 0, dead = 0, safe = released.Count, hurt = 0;
            foreach (Ped r in robbers) { if (!r) continue; if (r.IsDead) dead++; else if (Functions.IsPedArrested(r) || r.IsCuffed) caught++; }
            foreach (Ped h in hostages) { if (!h) continue; if (h.IsDead || h.Health < 150) hurt++; else safe++; }
            return "Hostage situation (" + outcome + ") : " + caught + " suspect(s) arrested, " + dead + " neutralized. Hostages safe: " + safe + ", injured or dead: " + hurt + ". Negotiations: " + talks + " appel(s).";
        }

        protected override void Cleanup()
        {
            if (breakout != null) breakout.Stop();
        }
    }
}
