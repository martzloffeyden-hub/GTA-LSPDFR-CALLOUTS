using System;
using BlaineCountyOps;
using CalloutCore;
using LSInterceptor;
using LSMajorIncident;

// Console tests of the pure rules of the three packs (no game needed). Exit code 1 if any check fails.
public static class CalloutTests
{
    private static int pass, fail;
    private static void Check(bool ok, string what) { if (ok) pass++; else { fail++; Console.WriteLine("FAIL " + what); } }
    private static bool Near(float a, float b) { return Math.Abs(a - b) < .01f; }

    public static int Main()
    {
        Core(); Interceptor(); Incident(); Blaine();
        Console.WriteLine("TESTS " + pass + " ok, " + fail + " echec(s)");
        return fail == 0 ? 0 : 1;
    }

    private static void Core()
    {
        Check(CoreRules.CompassFr(0f) == "north" && CoreRules.CompassFr(90f) == "west" && CoreRules.CompassFr(180f) == "south" && CoreRules.CompassFr(270f) == "east", "GTA compass (90 = west)");
        Check(CoreRules.CompassFr(-45f) == "north-east" && CoreRules.CompassFr(400f) == "north-west", "looped compass");
        Check(CoreRules.Kmh(82f) == 295, "82 m/s = 295 km/h");
        Check(Near(CoreRules.HeadingDelta(350f, 10f), 20f) && Near(CoreRules.HeadingDelta(10f, 350f), -20f), "heading difference by the shortest way");
        Check(CoreRules.Stuck(.5f, 4500, false, 30f) && !CoreRules.Stuck(.5f, 2000, false, 30f) && CoreRules.Stuck(20f, 0, true, 30f), "stuck 4 s or out of order");
        Check(!CoreRules.Stuck(0f, 9000, true, 5f), "never flees with an officer at the door");
        Check(CoreRules.MayCarjack(0, 2, 30f, 15f) && !CoreRules.MayCarjack(2, 2, 30f, 15f) && !CoreRules.MayCarjack(0, 2, 10f, 15f) && !CoreRules.MayCarjack(0, 2, 30f, 40f), "bounded carjacking");
        Check(CoreRules.Nitro(35f, 1f, 20000) && !CoreRules.Nitro(35f, 10f, 20000) && !CoreRules.Nitro(35f, 1f, 5000) && !CoreRules.Nitro(20f, 1f, 20000), "nitrous on straights only");
        Check(CoreRules.LightsMode(true, 100f, false) == 1 && CoreRules.LightsMode(true, 20f, true) == 0 && CoreRules.LightsMode(true, 50f, false) == -1, "lights off at night when falling back");
        Check(CoreRules.LightsMode(false, 100f, true) == 0 && CoreRules.LightsMode(false, 100f, false) == -1, "day: normal lights");
        Check(CoreRules.Night(23) && CoreRules.Night(4) && !CoreRules.Night(12), "night 8 pm-6 am");
        string plate = CoreRules.Plate(new Random(1));
        Check(plate.Length == 8 && char.IsDigit(plate[0]) && char.IsLetter(plate[2]) && char.IsDigit(plate[7]), "San Andreas plate 2-3-3");
        Check(CoreRules.ColorFr(10, 10, 10) == "black" && CoreRules.ColorFr(240, 240, 240) == "white" && CoreRules.ColorFr(200, 20, 20) == "red" && CoreRules.ColorFr(20, 40, 200) == "blue", "radio colours");
    }

    private static void Interceptor()
    {
        Check(Near(InterceptorRules.PingError(100f), 25f) && Near(InterceptorRules.PingError(2000f), 150f) && Near(InterceptorRules.PingError(500f), 60f), "GPS error bounded 25-150 m");
        Check(InterceptorRules.Visual(120f, false) && !InterceptorRules.Visual(120f, true), "less visible at night");
        Check(InterceptorRules.Scatter(140f, true) && !InterceptorRules.Scatter(140f, false) && InterceptorRules.Scatter(30f, false), "takeover: scatters on lights or contact");
        Check(InterceptorRules.MakeStand(60, 100f, true) && InterceptorRules.MakeStand(60, 900f, false) && InterceptorRules.MakeStand(301, 900f, true) && !InterceptorRules.MakeStand(60, 900f, true), "robbers: dig in");
        PursuitProfile s = InterceptorRules.Profile("supercar"), h = InterceptorRules.Profile("heist");
        Check(s.MaxSpeed > 80f && s.Nitro && s.MaxCarjacks == 2, "supercar: 295 km/h, nitrous, 2 carjackings");
        Check(h.Resistance >= 1f && h.SurrenderBadDamage < .1f && !h.LightsOffAtNight, "robbers: do not surrender");
    }

    private static void Incident()
    {
        Check(IncidentRules.Joaat("FOGGY") == IncidentRules.Joaat("foggy") && IncidentRules.Joaat("RAIN") != IncidentRules.Joaat("CLEAR"), "joaat hash is case-insensitive");
        Check(IncidentRules.Joaat("a") == 0xCA2E9442u, "reference joaat");
        Check(IncidentRules.PileupCause(IncidentRules.Joaat("FOGGY"), 0f, 12) == Cause.Fog, "brouillard");
        Check(IncidentRules.PileupCause(IncidentRules.Joaat("CLEAR"), .5f, 12) == Cause.Rain, "pluie");
        Check(IncidentRules.PileupCause(IncidentRules.Joaat("CLEAR"), 0f, 2) == Cause.Night && IncidentRules.PileupCause(IncidentRules.Joaat("CLEAR"), 0f, 14) == Cause.Distraction, "night / phone");
        Check(IncidentRules.PileupSize(Cause.Fog, 12, .99) == 12 && IncidentRules.PileupSize(Cause.Distraction, 12, 0) == 5 && IncidentRules.PileupSize(Cause.Fog, 6, .5) == 6, "pileup size bounded");
        float a0, l0, y0, a5, l5, y5;
        IncidentRules.Slot(0, .5, .5, out a0, out l0, out y0);
        IncidentRules.Slot(5, .5, .5, out a5, out l5, out y5);
        Check(a5 > a0 + 30f && Math.Abs(l0) <= 4.4f && Math.Abs(y5) <= 35f, "wrecks spaced out, in the lanes");
        Check(IncidentRules.TriageOf(Cause.Distraction, .01) == Triage.Deceased && IncidentRules.TriageOf(Cause.Distraction, .9) == Triage.Minor && IncidentRules.TriageOf(Cause.Fog, .25) == Triage.Immediate, "START triage");
        Check(IncidentRules.TreatMs(Triage.Immediate) > IncidentRules.TreatMs(Triage.Minor), "longer care for the absolute emergency");
        Check(IncidentRules.Heat(50f, 10, 0, 10f) > 50f && IncidentRules.Heat(50f, 10, 3, 10f) < 50f && Near(IncidentRules.Heat(99.9f, 40, 0, 60f), 100f), "tanker: fire heats, hoses cool");
        Check(Near(IncidentRules.Heat(50f, 40, 0, 1f), IncidentRules.Heat(50f, 12, 0, 1f)), "heating capped at 12 fires");
        Check(IncidentRules.Bleve(100f) && !IncidentRules.Bleve(99f), "BLEVE a 100 %");
        Check(IncidentRules.Tension(50f, 10f, true, false, false, false) > IncidentRules.Tension(50f, 10f, false, false, false, false), "sirens agitate the robbers");
        Check(IncidentRules.Talk(60f, 0, .5) < 60f && IncidentRules.Talk(60f, 0, .05) > 60f, "negotiating calms, unless they hang up");
        Check(60f - IncidentRules.Talk(60f, 0, .5) > 60f - IncidentRules.Talk(60f, 5, .5), "each call carries less");
        Check(IncidentRules.Next(10f, 3, 60, .9) == SiegeMove.Surrender && IncidentRules.Next(95f, 3, 60, .1) == SiegeMove.Breakout && IncidentRules.Next(95f, 3, 60, .9) == SiegeMove.Firefight, "siege outcomes");
        Check(IncidentRules.Next(35f, 3, 60, .1) == SiegeMove.ReleaseHostage && IncidentRules.Next(35f, 1, 60, .1) == SiegeMove.None, "hostage release, never the last one");
    }

    private static void Blaine()
    {
        Check(BlaineRules.InCounty(2500f) && !BlaineRules.InCounty(-500f), "county jurisdiction");
        float cx = 0f, cy = 0f, r = 400f;
        BlaineRules.Lead(100f, 0f, ref cx, ref cy, ref r, 1f);
        Check(Near(cx, 100f) && r < 400f, "thermal camera: exact centre");
        float cx2 = 0f, cy2 = 0f, r2 = 400f;
        BlaineRules.Lead(100f, 0f, ref cx2, ref cy2, ref r2, .1f);
        Check(Near(cx2, 10f) && r2 > r, "unreliable witness: small step");
        Check(Near(BlaineRules.Grow(100f, 10f), 107f) && Near(BlaineRules.Grow(599f, 100f), 600f), "growing area, bounded");
        Check(BlaineRules.Spotted(35f, false, false) && !BlaineRules.Spotted(35f, true, false) && !BlaineRules.Spotted(35f, false, true), "spotted: less at night and crouched");
        Check(BlaineRules.Split(200f) && !BlaineRules.Split(300f) && BlaineRules.DropNow(100f) && !BlaineRules.DropNow(400f), "convoy and drop");
        Check(BlaineRules.Profile("inmate").MaxCarjacks == 2 && BlaineRules.Profile("cartel").Resistance > .9f, "county profiles");
    }
}
