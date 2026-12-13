using Laniakea;

namespace BloodshedMenu;

/// <summary>
/// The values the plugin publishes over the bridge. Safe from any thread; every read
/// returns its fallback while Bloodshed is not connected.
/// </summary>
public static class Live
{
    private const int HistoryLength = 60;
    private static readonly float[] KillRate = new float[HistoryLength];
    private static long _nextSample;

    public static LaniakeaBridge? Bridge { get; set; }

    public static bool Connected => Bridge?.Connected == true;

    public static T Get<T>(string name, T fallback) => Bridge is null ? fallback : Bridge.Value(name, fallback);

    public static float Hp => Get("Hp", 0f);
    public static float MaxHp => Math.Max(1f, Get("MaxHp", 100f));
    public static float XpPercent => Math.Clamp(Get("XpPercent", 0f), 0f, 100f);
    public static int Level => Get("Level", 0);
    public static int Kills => Get("Kills", 0);
    public static int Gold => Get("Gold", 0);
    public static int Revives => Get("Revives", 0);
    public static int Enemies => Get("Enemies", 0);
    public static float Seconds => Get("Time", 0f);
    public static bool InRun => Get("InRun", false);

    /// <summary>The game's own render size (Unity's Screen), which the plugin's aim circle is measured in.</summary>
    public static System.Numerics.Vector2? GameScreen
    {
        get
        {
            var w = Get("ScreenW", 0f);
            var h = Get("ScreenH", 0f);
            return Connected && w > 0f && h > 0f ? new System.Numerics.Vector2(w, h) : null;
        }
    }

    /// <summary>"08:42" for the run's clock.</summary>
    public static string Clock
    {
        get
        {
            var s = (int)Seconds;
            return $"{s / 60:00}:{s % 60:00}";
        }
    }

    /// <summary>Kills per minute, oldest first, one sample a second.</summary>
    public static ReadOnlySpan<float> KillsPerMinute => KillRate;

    /// <summary>Menu thread, every frame: takes a sample once a second.</summary>
    public static void Tick()
    {
        var now = Environment.TickCount64;
        if (now < _nextSample) return;
        _nextSample = now + 1000;
        Array.Copy(KillRate, 1, KillRate, 0, HistoryLength - 1);
        KillRate[^1] = Connected ? Get("KillsPerMinute", 0f) : 0f;
    }
}
