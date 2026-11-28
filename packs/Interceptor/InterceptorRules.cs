using CalloutCore;

namespace LSInterceptor
{
    // Pure rules of the pursuit pack (unit tested).
    public static class InterceptorRules
    {
        // Manufacturer GPS tracker: a ping every 10 s, error shrinking as the unit closes in (cell + GPS fusion).
        public const int PingMs = 10000;
        public static float PingError(float distToCar) { return CoreRules.Clamp(distToCar * .12f, 25f, 150f); }

        // Close enough to see the car with your own eyes (less at night, headlights only).
        public static bool Visual(float dist, bool night) { return dist < (night ? 90f : 140f); }

        // Takeover crew scatters when a marked unit closes in lit up, or as soon as anyone is on top of them.
        public static bool Scatter(float dist, bool sirenOn) { return dist < 45f || (sirenOn && dist < 160f); }

        // Armoured-truck crew abandons the vehicles and makes a stand: truck crippled or chase dragging on.
        public static bool MakeStand(int pursuitSec, float engineHealth, bool driveable)
        {
            return !driveable || engineHealth < 150f || pursuitSec > 300;
        }

        public static PursuitProfile Profile(string kind)
        {
            switch (kind)
            {
                case "supercar":   // 295 km/h top, near-pro driver, ditches the car and steals another twice
                    return new PursuitProfile
                    {
                        MaxSpeed = 82f, MinSpeed = 30f, Handling = 1f, Turns = .95f,
                        SurrenderTire = .03f, SurrenderTireCrash = .12f, SurrenderPit = .02f, SurrenderPitCrash = .1f,
                        SurrenderPitSlow = .05f, SurrenderBadDamage = .15f, BurstTireMult = .35f, Resistance = .85f,
                        AvgSurrenderMs = 90000, AvgBurstTireSurrenderMs = 80000, MaxCarjacks = 2, Nitro = true
                    };
                case "racer":
                    return new PursuitProfile
                    {
                        MaxSpeed = 70f, MinSpeed = 25f, Handling = .97f, Turns = .9f,
                        SurrenderTire = .1f, SurrenderTireCrash = .3f, SurrenderPit = .08f, SurrenderPitCrash = .25f,
                        SurrenderPitSlow = .1f, SurrenderBadDamage = .3f, BurstTireMult = .5f, Resistance = .6f,
                        AvgSurrenderMs = 50000, AvgBurstTireSurrenderMs = 45000, MaxCarjacks = 1, Nitro = true
                    };
                default:           // "heist": heavy vehicles, crew that never gives up while it can shoot
                    return new PursuitProfile
                    {
                        MaxSpeed = 52f, MinSpeed = 20f, Handling = .85f, Turns = .8f,
                        SurrenderTire = .02f, SurrenderTireCrash = .05f, SurrenderPit = .02f, SurrenderPitCrash = .05f,
                        SurrenderPitSlow = .02f, SurrenderBadDamage = .05f, BurstTireMult = .2f, Resistance = 1f,
                        AvgSurrenderMs = 180000, AvgBurstTireSurrenderMs = 150000, MaxCarjacks = 1, LightsOffAtNight = false
                    };
            }
        }
    }
}
