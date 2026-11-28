using System;

namespace CalloutCore
{
    // How hard a suspect fights a pursuit. Values feed LSPDFR's PedPursuitAttributes plus our persistence layer.
    public sealed class PursuitProfile
    {
        public float MaxSpeed = 55f, MinSpeed = 22f, Handling = .9f, Turns = .9f;   // m/s, 0-1
        public float SurrenderTire = .08f, SurrenderTireCrash = .2f, SurrenderPit = .08f, SurrenderPitCrash = .2f;
        public float SurrenderPitSlow = .1f, SurrenderBadDamage = .25f, BurstTireMult = .6f, Resistance = .7f;
        public int AvgSurrenderMs = 45000, AvgBurstTireSurrenderMs = 60000;
        public int MaxCarjacks = 1;
        public bool Nitro, LightsOffAtNight = true, AirUnit = true;
    }

    // Pure rules shared by the three packs (no RAGE types, unit tested).
    public static class CoreRules
    {
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

        // GTA headings: 0 = north, 90 = west, 180 = south, 270 = east.
        private static readonly string[] Compass = { "north", "north-west", "west", "south-west", "south", "south-east", "east", "north-east" };
        public static string CompassFr(float heading)
        {
            float h = ((heading % 360f) + 360f) % 360f;
            return Compass[(int)Math.Floor((h + 22.5f) / 45f) % 8];
        }

        public static int Kmh(float ms) { return (int)Math.Round(ms * 3.6f); }
        public static bool Night(int hour) { return hour >= 20 || hour < 6; }

        // Signed smallest difference between two headings, -180..180.
        public static float HeadingDelta(float a, float b)
        {
            return ((b - a) % 360f + 540f) % 360f - 180f;
        }

        // A suspect bails out of a car that is dead or pinned for 4 s, unless an officer is already at the door.
        public static bool Stuck(float speedMs, int stuckMs, bool undriveable, float playerDist)
        {
            if (playerDist < 8f) return false;
            return undriveable || (speedMs < 1.5f && stuckMs >= 4000);
        }

        // Carjacking a passing car to keep running: never with an officer within arm's reach.
        public static bool MayCarjack(int done, int max, float playerDist, float carDist)
        {
            return done < max && playerDist > 16f && carDist < 28f;
        }

        // Short burst of extra speed on a straight, at most every 15 s (tuned engine / nitrous).
        public static bool Nitro(float speedMs, float headingDelta, int sinceLastMs)
        {
            return speedMs > 28f && Math.Abs(headingDelta) < 4f && sinceLastMs > 15000;
        }

        // Lights killed at night once the patrol car falls back, back on when it closes in.
        public static int LightsMode(bool night, float playerDist, bool lightsOff)
        {
            if (!night) return lightsOff ? 0 : -1;
            if (!lightsOff && playerDist > 70f) return 1;   // 1 = forced off
            if (lightsOff && playerDist < 35f) return 0;    // 0 = normal
            return -1;                                      // no change
        }

        // San Andreas plate: 2 digits, 3 letters, 3 digits.
        public static string Plate(Random r)
        {
            const string L = "ABCDEFGHJKLMNPRSTUVWXYZ";
            return "" + r.Next(10) + r.Next(10) + L[r.Next(L.Length)] + L[r.Next(L.Length)] + L[r.Next(L.Length)] + r.Next(10) + r.Next(10) + r.Next(10);
        }

        // Colour name a witness would give over the radio.
        public static string ColorFr(int r, int g, int b)
        {
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            if (max < 45) return "black";
            if (max - min < 25) return max > 200 ? "white" : (max > 120 ? "light gray" : "dark gray");
            if (r >= g && r >= b) return g > 150 && b < 100 ? "yellow" : (g > 90 && b < 70 ? "orange" : (b > 120 ? "purple" : "red"));
            if (g >= r && g >= b) return r > 150 ? "yellow" : "green";
            return r > 120 ? "purple" : (g > 150 ? "sky blue" : "blue");
        }
    }
}
