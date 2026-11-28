using System.Drawing;
using Rage;

namespace CalloutCore
{
    // A search circle on the map fed by periodic position fixes (GPS tracker, radar, witness),
    // never the exact position: the officer still has to find the target with their own eyes.
    public sealed class Tracker
    {
        private readonly Scene scene;
        private readonly string name;
        private readonly Color color;
        private Blip area;
        public Vector3 Last;
        public uint NextPing;

        public Tracker(Scene s, string name, Color color) { scene = s; this.name = name; this.color = color; }

        public void Ping(Vector3 truePos, float error)
        {
            Last = truePos;
            Vector3 shown = truePos.Around2D(Rnd.Range(0f, error * .7f));
            if (area) scene.Unblip(area);
            area = scene.Area(shown, error, color, name);
            if (area) area.IsRouteEnabled = true;
        }

        public void Clear()
        {
            if (area) scene.Unblip(area);
            area = null;
        }
    }
}
