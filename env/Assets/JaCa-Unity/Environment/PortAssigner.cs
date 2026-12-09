using System.Collections.Generic;

/// <summary>
/// WebSocket ports of the artifacts made at runtime: one port per name, the same port every time. Corridors
/// and doors from 9000, objects from 9500.
/// </summary>
public static class PortAssigner
{
    private static readonly Dictionary<string, string> _assigned = new();
    private static int _next       = 9000;   // corridors and doors
    private static int _nextObject = 9500;   // object artifacts (separate range)

    // Port of a corridor or a door.
    public static string GetPort(string name)
    {
        if (!_assigned.ContainsKey(name))
            _assigned[name] = (_next++).ToString();
        return _assigned[name];
    }

    // Port of an object artifact: its own range, apart from corridors and doors.
    public static string GetObjectPort(string name)
    {
        if (!_assigned.ContainsKey(name))
            _assigned[name] = (_nextObject++).ToString();
        return _assigned[name];
    }
}