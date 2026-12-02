namespace ALPregnancy;

internal static class PregnancyPlugin
{
    internal sealed class LogSetting { internal bool Value = false; }
    internal static readonly LogSetting ConfigLog = new();
}
