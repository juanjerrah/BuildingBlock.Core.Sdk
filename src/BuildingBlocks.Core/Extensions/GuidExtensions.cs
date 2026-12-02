using System.Diagnostics.CodeAnalysis;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para <see cref="Guid"/>.</summary>
public static class GuidExtensions
{
    /// <summary>Indica se é <see cref="Guid.Empty"/>.</summary>
    public static bool IsEmpty(this Guid value) => value == Guid.Empty;

    /// <summary>Indica se é nulo ou <see cref="Guid.Empty"/>.</summary>
    public static bool IsNullOrEmpty([NotNullWhen(false)] this Guid? value) => value is null || value == Guid.Empty;
}
