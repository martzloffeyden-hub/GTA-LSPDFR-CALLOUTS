using CalloutCore;

namespace BlaineCountyOps
{
    // Pure rules of the county pack (unit tested).
    public static class BlaineRules
    {
        // Sheriff's jurisdiction: these calls only come in north of the Los Santos city limits.
        public static bool InCounty(float y) { return y > 1000f; }

        // Manhunt search circle. A lead moves the centre part-way toward the truth and shrinks it;
        // quality 0-1: unreliable witness .1, good witness .45-.7, vehicle theft report .9, thermal camera 1.
        public static void Lead(float trueX, float trueY, ref float cx, ref float cy, ref float radius, float quality)
        {
            quality = CoreRules.Clamp(quality, 0f, 1f);
            cx += (trueX - cx) * quality;
            cy += (trueY - cy) * quality;
            radius = CoreRules.Clamp(radius * (1f - .35f * quality), 60f, 600f);
        }

        // With no lead the area grows: a man on foot in rough country covers about 0.7 m/s net.
        public static float Grow(float radius, float dtSec) { return CoreRules.Clamp(radius + .7f * dtSec, 60f, 600f); }

        public static float WitnessQuality(double roll) { return roll < .2 ? .1f : (roll < .7 ? .45f : .7f); }

        // An officer sees a fugitive: shorter range at night and when he moves crouched.
        public static bool Spotted(float dist, bool night, bool stealth) { return dist < (night ? 25f : 40f) * (stealth ? .7f : 1f); }

        // Cartel convoy splits up when a unit gets within 220 m.
        public static bool Split(float dist) { return dist < 220f; }

        // Smuggler plane releases its load over the drop zone.
        public static bool DropNow(float dist2D) { return dist2D < 150f; }

        public static PursuitProfile Profile(string kind)
        {
            switch (kind)
            {
                case "cartel":
                    return new PursuitProfile
                    {
                        MaxSpeed = 50f, MinSpeed = 18f, Handling = .9f, Turns = .85f, SurrenderTire = .03f, SurrenderTireCrash = .08f,
                        SurrenderPit = .03f, SurrenderPitCrash = .08f, SurrenderPitSlow = .03f, SurrenderBadDamage = .1f,
                        BurstTireMult = .3f, Resistance = .95f, AvgSurrenderMs = 150000, MaxCarjacks = 1
                    };
                case "inmate":
                    return new PursuitProfile
                    {
                        MaxSpeed = 45f, MinSpeed = 15f, Handling = .7f, Turns = .7f, SurrenderBadDamage = .3f, Resistance = .8f,
                        AvgSurrenderMs = 70000, MaxCarjacks = 2, LightsOffAtNight = true
                    };
                default:   // "smuggler"
                    return new PursuitProfile
                    {
                        MaxSpeed = 48f, MinSpeed = 16f, Handling = .88f, Turns = .9f, SurrenderTire = .06f, SurrenderBadDamage = .2f,
                        Resistance = .75f, AvgSurrenderMs = 80000, MaxCarjacks = 1
                    };
            }
        }
    }
}
