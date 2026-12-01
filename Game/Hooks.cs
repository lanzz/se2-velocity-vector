using SE2Core;

namespace VelocityVector.Game;

/// <summary>
/// Feature declarations for the Velocity Vector HUD prototype.
/// </summary>
[FeatureDeclarations]
internal static class Hooks
{
    public static Feature VelocityHud = null!;

    public static void Declare()
    {
        VelocityHud = Feature.Define("Velocity vector HUD", VelocityMarkers.Declare);
    }
}
