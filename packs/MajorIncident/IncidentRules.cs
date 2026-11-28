using CalloutCore;

namespace LSMajorIncident
{
    public enum Cause { Fog, Rain, Night, Distraction }
    public enum Triage { Minor, Delayed, Immediate, Deceased }
    public enum SiegeMove { None, ReleaseHostage, Surrender, Breakout, Firefight }

    // Pure rules of the major-incident pack (unit tested).
    public static class IncidentRules
    {
        // GTA's joaat hash, to compare the current weather with its name.
        public static uint Joaat(string s)
        {
            uint h = 0;
            foreach (char c in s.ToLowerInvariant()) { h += c; h += h << 10; h ^= h >> 6; }
            h += h << 3; h ^= h >> 11; h += h << 15;
            return h;
        }

        // ---------------------------------------------------------------- freeway pileup
        public static Cause PileupCause(uint weather, float rain, int hour)
        {
            if (weather == Joaat("FOGGY")) return Cause.Fog;
            if (rain > .2f || weather == Joaat("RAIN") || weather == Joaat("THUNDER")) return Cause.Rain;
            if (hour >= 22 || hour < 5) return Cause.Night;
            return Cause.Distraction;
        }

        public static string CauseText(Cause c)
        {
            switch (c)
            {
                case Cause.Fog: return "dense fog, visibility under 50 m";
                case Cause.Rain: return "soaked road, aquaplaning at the head of the line";
                case Cause.Night: return "drunk driver at the head of the line";
                default: return "sudden slowdown, driver on the phone";
            }
        }

        // Low visibility and wet roads make longer chains (stopping distance).
        public static int PileupSize(Cause c, int max, double roll)
        {
            int lo = c == Cause.Fog ? 9 : (c == Cause.Rain ? 7 : 5);
            return CoreRules.Clamp(lo + (int)(roll * 4), 4, max);
        }

        // Car i of the chain: metres along the road, metres across, yaw offset (jackknifed up to 35 degrees).
        public static void Slot(int i, double r1, double r2, out float along, out float lateral, out float yaw)
        {
            along = i * 6.5f + (float)(r1 * 3.0);
            lateral = ((i % 3) - 1) * 3.6f + (float)((r2 - .5) * 1.4);
            yaw = (float)((r1 - .5) * 70.0);
        }

        // START triage of an occupant; fog and rain chains hit harder.
        public static Triage TriageOf(Cause c, double roll)
        {
            double severe = c == Cause.Fog || c == Cause.Rain ? 1.3 : 1.0;
            if (roll < .05 * severe) return Triage.Deceased;
            if (roll < .22 * severe) return Triage.Immediate;
            if (roll < .52 * severe) return Triage.Delayed;
            return Triage.Minor;
        }

        public static int TreatMs(Triage t) { return t == Triage.Immediate ? 14000 : (t == Triage.Delayed ? 9000 : 5000); }

        // ---------------------------------------------------------------- tanker fire
        // Shell temperature in %, 100 = BLEVE. Each fire heats it (capped), each hose on it cools it.
        public static float Heat(float heat, int fires, int hoses, float dtSec)
        {
            float rate = System.Math.Min(fires, 12) * .045f - hoses * .3f;
            return CoreRules.Clamp(heat + rate * dtSec, 0f, 100f);
        }

        public static bool Bleve(float heat) { return heat >= 100f; }

        // ---------------------------------------------------------------- hostage siege
        // Tension 0-100: fear and fatigue rise it, sirens and officers in their face rise it faster.
        public static float Tension(float t, float dtSec, bool sirensNear, bool officerClose, bool weaponDrawn, bool swat)
        {
            float rate = .08f + (sirensNear ? .6f : 0f) + (officerClose ? .4f : 0f) + (weaponDrawn && officerClose ? .3f : 0f) + (swat ? .15f : 0f);
            return CoreRules.Clamp(t + rate * dtSec, 0f, 100f);
        }

        // A negotiation call: works less each time, sometimes they hang up angry.
        public static float Talk(float t, int talksSoFar, double roll)
        {
            if (roll < .15) return CoreRules.Clamp(t + 8f, 0f, 100f);
            float calm = System.Math.Max(6f, 18f - 3f * talksSoFar);
            return CoreRules.Clamp(t - calm, 0f, 100f);
        }

        public static SiegeMove Next(float tension, int hostagesLeft, int elapsedSec, double roll)
        {
            if (tension <= 15f) return SiegeMove.Surrender;
            if (tension >= 90f) return roll < .6 ? SiegeMove.Breakout : SiegeMove.Firefight;
            if (tension <= 40f && hostagesLeft > 1 && roll < .35) return SiegeMove.ReleaseHostage;
            if (elapsedSec > 900 && roll < .3) return SiegeMove.Breakout;
            return SiegeMove.None;
        }
    }
}
