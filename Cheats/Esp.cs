using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace mod_menu
{
    /// <summary>Boxes, health bars, names and elite marks over the enemies, drawn with Unity's IMGUI.</summary>
    public partial class ModMenuBehaviour
    {
        private static readonly Color EliteGold = new(0.91f, 0.77f, 0.35f, 1f);
        private static readonly Color BarBack = new(0.16f, 0.08f, 0.08f, 0.85f);
        private static readonly Color BarLife = new(0.5f, 0.69f, 0.23f, 1f);
        private GUIStyle _espLabel;

        private void DrawEsp()
        {
            if (!(Cfg.EspBoxes || Cfg.EspHealth || Cfg.EspNames) || _cam == null || _menuOpen) return;
            if (Event.current.type != EventType.Repaint) return;

            if (_espLabel == null)
            {
                _espLabel = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.LowerCenter };
                _espLabel.normal.textColor = Color.white;
            }

            var myPos = _cam.transform.position;
            foreach (var foe in _foes)
            {
                if (!foe.Alive) continue;
                if (!ScreenBox(foe.Bounds, out var box)) continue;

                var ink = Cfg.EspElite && foe.Elite ? EliteGold : Cfg.EspColor;

                if (Cfg.EspBoxes) Outline(box, ink, foe.Elite && Cfg.EspElite ? 2f : 1.5f);

                if (Cfg.EspHealth)
                {
                    var bar = new Rect(box.x - 6f, box.y, 3f, box.height);
                    Fill(bar, BarBack);
                    var share = foe.HealthShare;
                    Fill(new Rect(bar.x, bar.yMax - bar.height * share, bar.width, bar.height * share), BarLife);
                }

                if (Cfg.EspNames)
                {
                    var metres = Vector3.Distance(myPos, foe.Body.transform.position);
                    var text = $"{(foe.Elite ? "ELITE " : "")}{foe.Name} · {metres:0} m";
                    _espLabel.normal.textColor = ink;
                    GUI.Label(new Rect(box.center.x - 120f, box.y - 20f, 240f, 18f), text, _espLabel);
                }
            }
        }

        /// <summary>The screen rectangle (GUI coordinates, y down) around a world box; false when it is behind the camera.</summary>
        [HideFromIl2Cpp]
        private bool ScreenBox(Bounds bounds, out Rect box)
        {
            box = default;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            var c = bounds.center;
            var e = bounds.extents;
            for (var i = 0; i < 8; i++)
            {
                var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var p = _cam.WorldToScreenPoint(corner);
                if (p.z <= 0f) return false;
                p.y = Screen.height - p.y;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            if (max.x < 0f || max.y < 0f || min.x > Screen.width || min.y > Screen.height) return false;
            box = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return box.width > 1f && box.height > 1f;
        }

        private static void Fill(Rect rect, Color colour)
        {
            GUI.color = colour;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void Outline(Rect r, Color colour, float width)
        {
            Fill(new Rect(r.x, r.y, r.width, width), colour);
            Fill(new Rect(r.x, r.yMax - width, r.width, width), colour);
            Fill(new Rect(r.x, r.y, width, r.height), colour);
            Fill(new Rect(r.xMax - width, r.y, width, r.height), colour);
        }
    }
}
