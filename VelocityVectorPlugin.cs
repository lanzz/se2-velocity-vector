using Keen.VRage.Core;
using Keen.VRage.Core.Plugins;
using Keen.VRage.Library.Utils;
using SE2Core;

namespace VelocityVector;

/// <summary>
/// SE2 prototype: VelocityVector.
///
/// Draws flight-path velocity markers (cockpit, or on foot with jetpack). White stem+circle at
/// +velocity; ~70% gray circled X at −velocity.
///
/// Layout (keeps game updates cheap):
///   Game\      Everything that touches the game or HUD: Harmony declare (Hooks.cs), seat/tick
///              (VelocityMarkers.cs), Avalonia overlay (Overlay.cs), projection (Projection.cs).
///              A game update means fixing this folder.
///   SE2Core\   Shared core, vendored (log, sessions, features, compat). Don't edit.
///
/// Load: SpaceEngineers2.exe "-plugins:C:\path\to\VelocityVector.dll"
/// Log:  %APPDATA%\SpaceEngineers2\VelocityVector\VelocityVector*.log
/// </summary>
public class VelocityVectorPlugin : IPlugin, IDisposable
{
    private readonly Timer _timer;
    private bool _installed;
    private int _tickQueued;
    private volatile bool _disposed;

    public VelocityVectorPlugin(PluginHost host)
    {
        // Keep the constructor tiny. The game relaunches itself once at startup, so this runs in
        // a bootstrapper process too, long before the engine or Avalonia exist. Never patch,
        // bind ports or touch game/Avalonia types here.
        Log.Init("VelocityVector");
        Log.Write("Plugin loaded.");
        _timer = new Timer(_ => Pump(), null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1));
    }

    private void Pump()
    {
        try
        {
            // Only the process that brings up the engine gets past this check.
            if (!_disposed && VRageCore.HasValue)
            {
                // Install on the engine thread — never create Avalonia objects / patch from the timer.
                if (!_installed && Interlocked.CompareExchange(ref _tickQueued, 1, 0) == 0)
                {
                    Singleton<VRageCore>.Instance.UpdateQueue.Enqueue(() =>
                    {
                        Interlocked.Exchange(ref _tickQueued, 0);
                        if (_disposed || _installed)
                            return;
                        _installed = true;
                        try { Feature.InstallAll(new HarmonyLib.Harmony("se2.VelocityVector".ToLowerInvariant())); }
                        catch (Exception ex) { Log.Write($"Install failed: {ex}"); }
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Pump error: {ex.Message}");
        }
        Log.Flush();
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Dispose();
        Log.Close();
    }
}
