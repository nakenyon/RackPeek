using System.ComponentModel.DataAnnotations;

namespace RackPeek.Domain.Resources.SubResources;

public static class PortGroupName {
    public const int MaxLength = 32;

    /// <summary>
    ///     Reads a port group name as typed. An empty value clears it (returns null).
    /// </summary>
    public static string? Parse(string value) {
        var trimmed = value.Trim();

        if (trimmed.Length == 0)
            return null;

        if (trimmed.Length > MaxLength)
            throw new ValidationException($"Port group name must be {MaxLength} characters or fewer.");

        return trimmed;
    }
}
