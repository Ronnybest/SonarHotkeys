namespace SonarHotkeys;

/// <summary>
/// Remembers where each Sonar route (a Classic channel, or a Streamer mix) sends its sound. When a device disappears,
/// Sonar moves its routes to another device and leaves them there after the device comes back; this finds such routes
/// so they can be moved back. A route that is changed again while its device is away, by the user or a preset, is let go.
/// </summary>
public sealed class RouteKeeper
{
    private Dictionary<string, string> _last = [];
    // Names of every device seen, so a device that comes back under a new id is still recognized.
    private readonly Dictionary<string, string> _names = [];
    private readonly Dictionary<string, (string Device, string Fallback)> _waiting = [];

    /// <summary>Routes whose device is away, with the device they wait for.</summary>
    public IReadOnlyDictionary<string, string> Waiting => _waiting.ToDictionary(p => p.Key, p => p.Value.Device);

    /// <summary>
    /// Takes the routes as Sonar has them now and the devices present now, and returns the routes to move back,
    /// with the id the device they had before it disappeared has now.
    /// </summary>
    public Dictionary<string, string> Update(IReadOnlyDictionary<string, string> routes, IReadOnlyList<Choice> present)
    {
        foreach (var device in present) _names[device.Id] = device.Name;
        bool Present(string id) => present.Any(d => d.Id == id);
        var back = new Dictionary<string, string>();
        // Routes of the other mode do not exist now; switching modes back must not move them.
        foreach (string key in _waiting.Keys.Where(k => !routes.ContainsKey(k)).ToList()) _waiting.Remove(key);
        foreach (var (key, device) in routes)
        {
            if (_waiting.TryGetValue(key, out var waiting))
            {
                if (device != waiting.Fallback) _waiting.Remove(key);
                else if ((Present(waiting.Device) ? waiting.Device : DeviceNames.FindByName(present, _names.GetValueOrDefault(waiting.Device, ""))) is { } target
                    && target != device)
                    back[key] = target;
            }
            else if (_last.TryGetValue(key, out string? before) && before.Length > 0 && before != device && !Present(before))
                _waiting[key] = (before, device);
        }
        _last = new(routes);
        return back;
    }

    /// <summary>Records that a route was moved back to its device.</summary>
    public void Returned(string key, string device)
    {
        _waiting.Remove(key);
        _last[key] = device;
    }
}
