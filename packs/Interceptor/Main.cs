using System;
using CalloutCore;
using LSPD_First_Response.Mod.API;
using Rage;

namespace LSInterceptor
{
    // LS Interceptor: high-speed, persistent vehicle pursuits (stolen exotic, street takeover, armoured-truck heist).
    public sealed class Main : Plugin
    {
        internal static Ini Cfg;

        public override void Initialize()
        {
            Log.Tag = "LS Interceptor";
            Functions.OnOnDutyStateChanged += OnDuty;
            Log.Info("loaded, waiting for the shift to start");
        }

        public override void Finally() { Log.Info("unloaded"); }

        private static void OnDuty(bool onDuty)
        {
            if (!onDuty) return;
            try
            {
                Cfg = new Ini(@"Plugins\LSPDFR\LSInterceptor.ini");
                int n = 0;
                if (Cfg.Bool("Callouts", "SupercarVolee", true)) { Functions.RegisterCallout(typeof(StolenSupercar)); n++; }
                if (Cfg.Bool("Callouts", "RodeoUrbain", true)) { Functions.RegisterCallout(typeof(StreetTakeover)); n++; }
                if (Cfg.Bool("Callouts", "FourgonBlinde", true)) { Functions.RegisterCallout(typeof(ArmoredHeist)); n++; }
                Game.DisplayNotification("~b~LS Interceptor~s~: " + n + " pursuit calls active.");
                Log.Info("on duty, " + n + " callouts registered");
            }
            catch (Exception e) { Log.Info("REGISTER_ERROR " + e); }
        }
    }
}
