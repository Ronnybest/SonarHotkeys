using System.Text.RegularExpressions;

namespace SonarHotkeys;

/// <summary>
/// Finds a device again by its name. A USB device without a serial number gets a new id from Windows when it is
/// plugged into another port, and Windows may number the new one: "Speakers (2- REDMI …)".
/// </summary>
public static partial class DeviceNames
{
    [GeneratedRegex(@"(?<=\()\d+-\s*")]
    private static partial Regex InstanceNumber();

    public static string Normalize(string name) => InstanceNumber().Replace(name, "").Trim();

    /// <summary>The id of the only device with the same name, or null when there is none or more than one.</summary>
    public static string? FindByName(IEnumerable<Choice> devices, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        string wanted = Normalize(name);
        var matches = devices.Where(d => string.Equals(Normalize(d.Name), wanted, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return matches.Count == 1 ? matches[0].Id : null;
    }
}
