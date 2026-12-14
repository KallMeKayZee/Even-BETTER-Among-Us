#nullable disable
using System.Threading;

namespace BetterAmongUs.Farm;

internal static class Counters
{
	private static int _roundProtects;

	private static int _roundCracks;

	private static int _roundKills;

	private static int _roundBlocked;

	private static int _roundRemovals;

	private static int _sessionProtects;

	private static int _sessionCracks;

	private static int _sessionKills;

	private static int _sessionBlocked;

	private static int _sessionRemovals;

	internal static int RoundRemovals => Volatile.Read(ref _roundRemovals);

	internal static int SessionRemovals => Volatile.Read(ref _sessionRemovals);

	internal static int RoundProtects => Volatile.Read(ref _roundProtects);

	internal static int RoundCracks => Volatile.Read(ref _roundCracks);

	internal static int RoundKills => Volatile.Read(ref _roundKills);

	internal static int RoundBlocked => Volatile.Read(ref _roundBlocked);

	internal static int SessionProtects => Volatile.Read(ref _sessionProtects);

	internal static int SessionCracks => Volatile.Read(ref _sessionCracks);

	internal static int SessionKills => Volatile.Read(ref _sessionKills);

	internal static int SessionBlocked => Volatile.Read(ref _sessionBlocked);

	internal static void Removal()
	{
		System.Threading.Interlocked.Increment(ref _roundRemovals);
		System.Threading.Interlocked.Increment(ref _sessionRemovals);
	}

	internal static void Protect()
	{
		System.Threading.Interlocked.Increment(ref _roundProtects);
		System.Threading.Interlocked.Increment(ref _sessionProtects);
	}

	internal static void Crack()
	{
		System.Threading.Interlocked.Increment(ref _roundCracks);
		System.Threading.Interlocked.Increment(ref _sessionCracks);
	}

	internal static void Kill()
	{
		System.Threading.Interlocked.Increment(ref _roundKills);
		System.Threading.Interlocked.Increment(ref _sessionKills);
	}

	internal static void Block()
	{
		System.Threading.Interlocked.Increment(ref _roundBlocked);
		System.Threading.Interlocked.Increment(ref _sessionBlocked);
	}

	internal static void NewRound()
	{
		System.Threading.Interlocked.Exchange(ref _roundProtects, 0);
		System.Threading.Interlocked.Exchange(ref _roundCracks, 0);
		System.Threading.Interlocked.Exchange(ref _roundKills, 0);
		System.Threading.Interlocked.Exchange(ref _roundBlocked, 0);
		System.Threading.Interlocked.Exchange(ref _roundRemovals, 0);
	}

	internal static void ResetSession()
	{
		NewRound();
		System.Threading.Interlocked.Exchange(ref _sessionProtects, 0);
		System.Threading.Interlocked.Exchange(ref _sessionCracks, 0);
		System.Threading.Interlocked.Exchange(ref _sessionKills, 0);
		System.Threading.Interlocked.Exchange(ref _sessionBlocked, 0);
		System.Threading.Interlocked.Exchange(ref _sessionRemovals, 0);
	}
}
