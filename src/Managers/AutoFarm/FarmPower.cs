using System.Runtime.InteropServices;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Keeps Windows from sleeping while the Auto Farm runs. On laptops with Modern Standby the PC goes to sleep
/// soon after the screen turns off for inactivity, which drops the connection and the sign-in in the middle
/// of a match. This asks Windows to keep the system and the screen on, like a video player does, and lets
/// go again when the farm stops. Closing the lid or pressing the power button still puts the PC to sleep.
/// </summary>
internal static class FarmPower
{
    private const uint EsContinuous = 0x80000000;
    private const uint EsSystemRequired = 0x00000001;
    private const uint EsDisplayRequired = 0x00000002;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    private static bool? _awake;

    /// <summary>Must be called from the game's main thread (the request belongs to the calling thread).</summary>
    internal static void KeepAwake(bool on)
    {
        if (_awake == on)
            return;

        try
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return;

            uint result = SetThreadExecutionState(on ? EsContinuous | EsSystemRequired | EsDisplayRequired : EsContinuous);
            bool wasAwake = _awake == true;
            _awake = on;
            if (on || wasAwake)
                FarmBridge.Log(on ? "Keeping the PC and screen awake while the farm runs." : "The PC may sleep again.");
            if (result == 0)
                FarmBridge.Log("Windows did not accept the keep-awake request.");
        }
        catch (System.Exception ex)
        {
            _awake = on;
            FarmBridge.Log($"Could not change the keep-awake request: {ex.Message}");
        }
    }
}
