using System;
using CalloutCore;
using LSPD_First_Response.Mod.API;
using Rage;

namespace BlaineCountyOps
{
    // Blaine County Ops: sheriff's calls outside the city (desert cartel convoy, prison break manhunt,
    // air smuggling drop). They only come in north of the Los Santos city limits.
    public sealed class Main : Plugin
    {
        internal static Ini Cfg;

        public override void Initialize()
        {
            Log.Tag = "Blaine County Ops";
            Functions.OnOnDutyStateChanged += OnDuty;
            Log.Info("loaded, waiting for the shift to start");
        }

        public override void Finally() { Log.Info("unloaded"); }

        private static void OnDuty(bool onDuty)
        {
            if (!onDuty) return;
            try
            {
                Cfg = new Ini(@"Plugins\LSPDFR\BlaineCountyOps.ini");
                int n = 0;
                if (Cfg.Bool("Callouts", "ConvoiCartel", true)) { Functions.RegisterCallout(typeof(CartelConvoy)); n++; }
                if (Cfg.Bool("Callouts", "EvasionPrison", true)) { Functions.RegisterCallout(typeof(PrisonBreak)); n++; }
                if (Cfg.Bool("Callouts", "LargageAerien", true)) { Functions.RegisterCallout(typeof(SmugglerPlane)); n++; }
                Game.DisplayNotification("~g~Blaine County Ops~s~: " + n + " county calls active (north of Los Santos).");
                Log.Info("on duty, " + n + " callouts registered");
            }
            catch (Exception e) { Log.Info("REGISTER_ERROR " + e); }
        }
    }
}
