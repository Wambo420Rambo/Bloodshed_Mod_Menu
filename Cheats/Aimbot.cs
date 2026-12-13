using UnityEngine;

namespace mod_menu
{
    public partial class ModMenuBehaviour
    {
        // ── Aimbot fields ─────────────────────────────────────────────────
        private bool _aimbotEnabled;
        private bool _drawCircle = true;
        private float _circleRadius = 150f;
        private float _aimSmoothing = 10f;
        private GameObject _currentTarget;
        private Foe _currentFoe;
        private Texture2D _circleTex, _circleInnerTex;
        private float _circleSpin;
        private readonly KeyState _aimKey = new();

        // ── Called from Update ────────────────────────────────────────────

        private void UpdateAimbot()
        {
            var keyActive = _aimKey.Active(Cfg.AimKey);
            if (!_aimbotEnabled || _menuOpen || !keyActive)
            {
                _currentTarget = null;
                _currentFoe = null;
                return;
            }

            _currentFoe = PickTarget();
            _currentTarget = _currentFoe?.Body;
            if (_currentFoe != null)
                AimAt(_currentFoe.AimPoint(Cfg.AimSpot));
        }

        // ── Called from OnGUI ─────────────────────────────────────────────

        private void DrawAimbotCircle()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_circleTex == null) _circleTex = CreateSigilTexture(512);
            if (_circleInnerTex == null) _circleInnerTex = CreateInnerRingTexture(256);

            var r = _circleRadius;
            Vector2 c = new(Screen.width / 2f, Screen.height / 2f);
            var ink = Cfg.EspColor;
            var locked = _currentTarget != null;
            var pulse = locked ? 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 9f) : 0.6f;

            // A faint dark halo under the ring keeps it readable on bright floors.
            GUI.color = new Color(0f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(c.x - r - 1.5f, c.y - r - 1.5f, r * 2f + 3f, r * 2f + 3f), _circleTex);

            // The sigil ring turns slowly; faster when a target is held.
            var saved = GUI.matrix;
            _circleSpin = (_circleSpin + Time.unscaledDeltaTime * (locked ? 40f : 8f)) % 360f;
            GUIUtility.RotateAroundPivot(_circleSpin, c);
            GUI.color = new Color(ink.r, ink.g, ink.b, pulse);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), _circleTex);
            GUI.matrix = saved;

            // Inner ring turns the other way.
            var ri = r * 0.86f;
            GUIUtility.RotateAroundPivot(-_circleSpin * 0.6f, c);
            GUI.color = new Color(ink.r, ink.g, ink.b, pulse * 0.45f);
            GUI.DrawTexture(new Rect(c.x - ri, c.y - ri, ri * 2f, ri * 2f), _circleInnerTex);
            GUI.matrix = saved;

            // Centre mark.
            GUI.color = new Color(ink.r, ink.g, ink.b, locked ? 1f : 0.7f);
            GUI.DrawTexture(new Rect(c.x - 1.5f, c.y - 1.5f, 3f, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // ── Target selection ──────────────────────────────────────────────

        /// <summary>The enemy to aim at among those inside the circle and in sight, by the menu's "Ziel" rule.</summary>
        private Foe PickTarget()
        {
            if (_cam == null) return null;

            Vector2 screenCenter = new(Screen.width / 2f, Screen.height / 2f);
            var myPos = _cam.transform.position;
            Foe best = null;
            var bestScore = float.MaxValue;

            foreach (var foe in _foes)
            {
                if (!foe.Alive) continue;

                // The circle test uses the point the aimbot would aim at, like the Codex's preview.
                var aimPoint = foe.AimPoint(Cfg.AimSpot);
                var screenPos = _cam.WorldToScreenPoint(aimPoint);

                // Behind camera or off-screen
                if (screenPos.z <= 0f) continue;
                if (screenPos.x < 0f || screenPos.x > Screen.width ||
                    screenPos.y < 0f || screenPos.y > Screen.height) continue;

                // Outside aim circle
                if (Vector2.Distance(screenCenter, new Vector2(screenPos.x, screenPos.y)) > _circleRadius)
                    continue;

                // Visibility raycast to the same point
                var direction = aimPoint - myPos;
                if (Physics.Raycast(myPos, direction, out RaycastHit hit, direction.magnitude))
                    if (!hit.collider.gameObject.CompareTag("Enemy")) continue;

                var distance = Vector3.Distance(myPos, foe.Body.transform.position);
                var score = Cfg.AimTarget switch
                {
                    AimTarget.LowestHealth => (foe.Health != null ? foe.Health.currentHealth : 0f) * 1000f + distance,
                    AimTarget.EliteFirst => (foe.Elite ? 0f : 100_000f) + distance,
                    _ => distance,
                };
                if (score >= bestScore) continue;

                bestScore = score;
                best = foe;
            }

            return best;
        }

        private void AimAt(Vector3 aimPoint)
        {
            if (_cam == null || _controller == null) return;

            var targetRot = Quaternion.LookRotation(aimPoint - _cam.transform.position);

            var yaw = targetRot.eulerAngles.y;
            var pitch = targetRot.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;

            var t = Time.deltaTime * _aimSmoothing;

            _controller.mouseLook.m_CharacterTargetRot = Quaternion.Slerp(
                _controller.mouseLook.m_CharacterTargetRot,
                Quaternion.Euler(0f, yaw, 0f), t);

            _controller.mouseLook.m_CameraTargetRot = Quaternion.Slerp(
                _controller.mouseLook.m_CameraTargetRot,
                Quaternion.Euler(pitch, 0f, 0f), t);
        }

        /// <summary>A white ring with ticks and four diamonds, tinted when drawn.</summary>
        private static Texture2D CreateSigilTexture(int size)
        {
            var half = size / 2f;
            return Paint(size, (x, y) =>
            {
                var dx = x + 0.5f - half;
                var dy = y + 0.5f - half;
                var d = Mathf.Sqrt(dx * dx + dy * dy) / half;   // 0 centre, 1 edge
                var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (angle < 0f) angle += 360f;

                var a = Band(d, 0.965f, 0.012f);                            // main ring
                a = Mathf.Max(a, Band(d, 0.925f, 0.004f) * 0.55f);          // thin echo ring

                // 24 short ticks between the rings, longer every 90°.
                var tickPos = angle % 15f;
                var onTick = Mathf.Min(tickPos, 15f - tickPos) * Mathf.Deg2Rad * d * half < 1.1f;
                var major = Mathf.Min(angle % 90f, 90f - angle % 90f) < 0.6f;
                if (onTick && d > (major ? 0.84f : 0.9f) && d < 0.965f) a = Mathf.Max(a, major ? 0.95f : 0.6f);

                // Diamonds on the ring at 45°, 135°, 225°, 315°.
                for (var k = 0; k < 4; k++)
                {
                    var rad = (45f + 90f * k) * Mathf.Deg2Rad;
                    var px = Mathf.Cos(rad) * 0.965f * half;
                    var py = Mathf.Sin(rad) * 0.965f * half;
                    var m = (Mathf.Abs(dx - px) + Mathf.Abs(dy - py)) / half;
                    a = Mathf.Max(a, Mathf.Clamp01((0.045f - m) / 0.008f));
                }
                return a;
            });
        }

        /// <summary>A dashed inner ring.</summary>
        private static Texture2D CreateInnerRingTexture(int size)
        {
            var half = size / 2f;
            return Paint(size, (x, y) =>
            {
                var dx = x + 0.5f - half;
                var dy = y + 0.5f - half;
                var d = Mathf.Sqrt(dx * dx + dy * dy) / half;
                var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 180f;
                var dash = angle % 20f < 11f ? 1f : 0f;
                return Band(d, 0.97f, 0.014f) * dash;
            });
        }

        /// <summary>1 inside a soft band of the given centre and half width (in radius units), fading to 0.</summary>
        private static float Band(float d, float centre, float halfWidth) =>
            Mathf.Clamp01(1f - (Mathf.Abs(d - centre) - halfWidth) / 0.006f);

        private static Texture2D Paint(int size, System.Func<int, int, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(x, y));
            texture.SetPixels(pixels);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }
    }
}
