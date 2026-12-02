using System.Diagnostics;

namespace BuildingBlocks.Core.Diagnostics;

/// <summary>Obtém o trace id da operação corrente (W3C/OpenTelemetry).</summary>
internal static class TraceIdAccessor
{
    public static string? Current => Activity.Current switch
    {
        { IdFormat: ActivityIdFormat.W3C } activity => activity.TraceId.ToHexString(),
        { } activity => activity.RootId,
        null => null,
    };
}
