using Angband.Core.Geometry;

namespace Angband.Input;

/// <summary>
/// A push of a stick: the way it points (snapped to eight), the raw position (each axis -1..1, y down
/// positive), whether it has just left the dead zone or turned (a flick) and how long it has been held.
/// </summary>
public readonly record struct StickPush(Direction Direction, double X, double Y, bool Initial, TimeSpan Held);
