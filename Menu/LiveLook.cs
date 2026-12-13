using System.Reflection;
using Laniakea;

namespace BloodshedMenu;

/// <summary>
/// Language and notice corner without a restart. Laniakea UI 1.3.0 takes both as start values only, but keeps
/// them in its app context: the translation (whose cache is cleared when it is set) and the notice corner.
/// This sets those two directly. Call on the menu thread (from a Frame handler), where the context is current.
/// If a later Laniakea version moves them, it returns false and the caller restarts the Codex instead.
/// </summary>
public static class LiveLook
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic;

    public static bool Apply(Func<string, string?> translate, ScreenCorner corner)
    {
        try
        {
            var asm = typeof(LaniakeaMenu).Assembly;
            var contextType = asm.GetType("Laniakea.Host.LaniakeaContext", throwOnError: true)!;
            var context = contextType.GetProperty("Current", Any | BindingFlags.Static)!.GetValue(null);
            contextType.GetProperty("Translate", Any | BindingFlags.Instance)!.SetValue(context, translate);

            var notices = asm.GetType("Laniakea.Host.Notifications", throwOnError: true)!;
            notices.GetProperty("Corner", Any | BindingFlags.Static)!.SetValue(null, corner);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
