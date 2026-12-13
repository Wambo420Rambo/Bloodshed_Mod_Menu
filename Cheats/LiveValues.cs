using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    /// <summary>The numbers the Codex shows on its dashboard and the hunter's card, sent over the bridge.</summary>
    public partial class ModMenuBehaviour
    {
        private const float KillWindow = 60f;

        private readonly System.Collections.Generic.Queue<(float Time, int Kills)> _killSamples = new();
        private float _nextKillSample;
        private bool _publishedIdle;
        private TimerManager _timer;

        private void PublishLive()
        {
            _publishedIdle = false;
            var hp = _health != null ? _health.currentHealth : 0f;
            _link.Publish("Hp", hp);
            _link.Publish("MaxHp", MaxLife());
            _link.Publish("Enemies", _foes.Count);
            _link.Publish("InRun", true);
            _link.Publish("ScreenW", Screen.width);
            _link.Publish("ScreenH", Screen.height);

            if (_stats != null)
            {
                var cap = _stats.experienceCap;
                _link.Publish("XpPercent", cap > 0f ? Mathf.Clamp(_stats.experience / cap * 100f, 0f, 100f) : 0f);
                _link.Publish("Level", _stats.level);
                _link.Publish("Kills", _stats.kills);
                _link.Publish("Gold", Mathf.RoundToInt(_stats.money));
                _link.Publish("Revives", _stats.revivals);
                _link.Publish("KillsPerMinute", KillsPerMinute(_stats.kills));
            }

            if (_timer == null) _timer = FindObjectOfType<TimerManager>();
            if (_timer != null) _link.Publish("Time", _timer.currentTime);
        }

        /// <summary>Outside a run: one message saying so, then quiet.</summary>
        private void PublishIdle()
        {
            if (_publishedIdle) return;
            _publishedIdle = true;
            _timer = null;
            _killSamples.Clear();
            _link.Publish("InRun", false);
            _link.Publish("Enemies", 0);
            _link.Publish("KillsPerMinute", 0f);
        }

        /// <summary>Kills over the last minute, from one sample a second (scaled up while the run is younger).</summary>
        private float KillsPerMinute(int kills)
        {
            var now = Time.unscaledTime;
            if (now >= _nextKillSample)
            {
                _nextKillSample = now + 1f;
                _killSamples.Enqueue((now, kills));
                while (_killSamples.Count > 0 && now - _killSamples.Peek().Time > KillWindow) _killSamples.Dequeue();
            }

            if (_killSamples.Count < 2) return 0f;
            var oldest = _killSamples.Peek();
            var span = Mathf.Max(1f, now - oldest.Time);
            return Mathf.Max(0, kills - oldest.Kills) * 60f / span;
        }
    }
}
