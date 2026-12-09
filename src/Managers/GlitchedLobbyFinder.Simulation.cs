using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// A test run of the search loop that never talks to a server and never plays a game (no XP, no lobbies).
/// Lobby creation, the solo game and the XP verdict are replaced by short pretend steps, so the loop's own
/// rules can be checked quickly: no attempt limit, the wait between attempts, the growing wait after failures
/// (attempts 4 and 5 pretend that the lobby could not be made), and that the search stops for good when a
/// glitched lobby is found (at attempt SimulateFoundAtAttempt). Turned on with SimulateForTesting.
/// </summary>
internal static partial class GlitchedLobbyFinder
{
    private static IEnumerator<FinderWait> RunSimulation()
    {
        int foundAt = GlitchedLobbyFinderConfig.SimulateFoundAtAttempt;
        Log($"SIMULATION: no lobbies, no games. Attempts 4 and 5 pretend to fail, attempt {foundAt} pretends to be glitched. " +
            $"Between attempts={GlitchedLobbyFinderConfig.SecondsBetweenAttempts}s.");

        for (_attempt = 1; ; _attempt++)
        {
            _code = null;
            SetHead();
            StatusVerdict = null;
            Log($"SIMULATION: attempt {_attempt} starts at t={Time.realtimeSinceStartup:0.00}s.");

            SetStatus("Creating a lobby (simulated)");
            yield return FinderWait.Seconds(0.8f);

            if (_attempt == 4 || _attempt == 5)
            {
                if (!CountFailure("simulated lobby creation failure"))
                    yield break;

                foreach (var w in Backoff()) yield return w;
                continue;
            }

            _failStreak = 0;
            _code = "SIM" + (_attempt % 1000).ToString("000");
            SetHead();

            SetStatus("Solo game running (simulated)");
            yield return FinderWait.Seconds(0.8f);

            if (_attempt >= foundAt)
            {
                FoundCode = _code;
                ShowVerdict(FinderVerdict.Glitched, "simulated");
                Log($"SIMULATION: glitched lobby {_code} found at attempt {_attempt}, the search ends here.");
                yield return FinderWait.Seconds(1.5f);
                FoundDetail = "Simulated, no real lobby";
                ShowFoundBanner = true;
                SendFoundMessage(false, "simulated");
                Finish($"Glitched lobby found: {FoundCode}", restoreRegion: true);
                yield break;
            }

            ShowVerdict(FinderVerdict.Normal, "simulated");
            yield return FinderWait.Seconds(0.8f);
            foreach (var w in Pause()) yield return w;
        }
    }
}
