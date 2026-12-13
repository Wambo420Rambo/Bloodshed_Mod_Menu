using UnityEngine;

namespace mod_menu
{
    public partial class ModMenuBehaviour
    {
        private const float RadarRange = 60f;   // metres from the centre to the edge
        private Texture2D _radarDisc, _radarDot;

        /// <summary>A round radar in the top right: the player in the middle facing up, enemies as dots, elites larger and gold.</summary>
        private void DrawRadar()
        {
            if (Event.current.type != EventType.Repaint || _cam == null) return;
            if (_radarDisc == null) _radarDisc = CreateRadarDisc(256);
            if (_radarDot == null) _radarDot = Paint(32, (x, y) =>
            {
                var dx = x + 0.5f - 16f; var dy = y + 0.5f - 16f;
                return Mathf.Clamp01(15f - Mathf.Sqrt(dx * dx + dy * dy));
            });

            var size = Mathf.Clamp(Cfg.RadarSize, 80f, 400f);
            var r = size / 2f;
            // Where the Codex placed it (centre, 0–1 of the screen), kept fully on screen.
            Vector2 c = new(
                Mathf.Clamp(Cfg.RadarPos.x * Screen.width, r + 4f, Screen.width - r - 4f),
                Mathf.Clamp(Cfg.RadarPos.y * Screen.height, r + 4f, Screen.height - r - 4f));
            var ink = Cfg.EspColor;

            GUI.color = new Color(0.07f, 0.02f, 0.02f, 0.72f);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, size, size), _radarDot);
            GUI.color = new Color(ink.r, ink.g, ink.b, 0.8f);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, size, size), _radarDisc);

            // The sweep: a thin line that turns once every three seconds.
            var saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime * 120f % 360f, c);
            GUI.color = new Color(ink.r, ink.g, ink.b, 0.35f);
            GUI.DrawTexture(new Rect(c.x - 0.75f, c.y - r + 3f, 1.5f, r - 3f), Texture2D.whiteTexture);
            GUI.matrix = saved;

            // Player: a small up-pointing wedge built from three bars.
            GUI.color = new Color(1f, 0.92f, 0.85f, 0.95f);
            GUI.DrawTexture(new Rect(c.x - 1.5f, c.y - 6f, 3f, 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(c.x - 5f, c.y + 2f, 10f, 2f), Texture2D.whiteTexture);

            var me = _cam.transform.position;
            var yaw = _cam.transform.eulerAngles.y * Mathf.Deg2Rad;
            var cos = Mathf.Cos(yaw);
            var sin = Mathf.Sin(yaw);
            var scale = (r - 6f) / RadarRange;

            foreach (var foe in _foes)
            {
                if (!foe.Alive) continue;
                var p = foe.Body.transform.position - me;
                // Rotate world offset into the camera's frame: right is +x, forward is up.
                var right = p.x * cos - p.z * sin;
                var ahead = p.x * sin + p.z * cos;
                Vector2 dot = new(right * scale, -ahead * scale);
                var far = dot.magnitude > r - 6f;
                if (far) dot = dot.normalized * (r - 6f);

                var s = foe.Elite ? 9f : 6f;
                GUI.color = foe.Elite
                    ? new Color(1f, 0.78f, 0.3f, far ? 0.55f : 1f)
                    : new Color(ink.r, ink.g, ink.b, far ? 0.45f : 1f);
                GUI.DrawTexture(new Rect(c.x + dot.x - s / 2f, c.y + dot.y - s / 2f, s, s), _radarDot);
            }
            GUI.color = Color.white;
        }

        /// <summary>Outer ring, two range rings and a faint cross.</summary>
        private static Texture2D CreateRadarDisc(int size)
        {
            var half = size / 2f;
            return Paint(size, (x, y) =>
            {
                var dx = x + 0.5f - half;
                var dy = y + 0.5f - half;
                var d = Mathf.Sqrt(dx * dx + dy * dy) / half;
                if (d > 1f) return 0f;
                var a = Band(d, 0.975f, 0.012f);
                a = Mathf.Max(a, Band(d, 0.66f, 0.003f) * 0.35f);
                a = Mathf.Max(a, Band(d, 0.33f, 0.003f) * 0.35f);
                if (Mathf.Abs(dx) < 0.6f || Mathf.Abs(dy) < 0.6f) a = Mathf.Max(a, 0.22f);
                return a;
            });
        }
    }
}
