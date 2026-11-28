using System;
using CalloutCore;
using LSPD_First_Response.Mod.API;
using Rage;

namespace LSMajorIncident
{
    // LS Major Incident: large scenes to manage (freeway pileup, hostage siege, burning fuel tanker).
    public sealed class Main : Plugin
    {
        internal static Ini Cfg;

        public override void Initialize()
        {
            Log.Tag = "LS Major Incident";
            Functions.OnOnDutyStateChanged += OnDuty;
            Log.Info("loaded, waiting for the shift to start");
        }

        public override void Finally() { Log.Info("unloaded"); }

        private static void OnDuty(bool onDuty)
        {
            if (!onDuty) return;
            try
            {
                Cfg = new Ini(@"Plugins\LSPDFR\LSMajorIncident.ini");
                int n = 0;
                if (Cfg.Bool("Callouts", "Carambolage", true)) { Functions.RegisterCallout(typeof(FreewayPileup)); n++; }
                if (Cfg.Bool("Callouts", "PriseOtages", true)) { Functions.RegisterCallout(typeof(BankSiege)); n++; }
                if (Cfg.Bool("Callouts", "CiterneEnFeu", true)) { Functions.RegisterCallout(typeof(TankerFire)); n++; }
                Cfg.Int("Carambolage", "VehiculesMax", 12);
                Game.DisplayNotification("~o~LS Major Incident~s~: " + n + " large-scale incidents active.");
                Log.Info("on duty, " + n + " callouts registered");
            }
            catch (Exception e) { Log.Info("REGISTER_ERROR " + e); }
        }
    }
}
