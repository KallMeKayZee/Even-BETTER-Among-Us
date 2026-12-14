#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Threading.Tasks;

namespace BetterAmongUs.Farm.Client;

public sealed class GlitchList
{
	public const string DefaultUrl = "https://api.augl.net/v1/glitched";

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(8.0)
	};

	private bool _running;

	private double _intervalMs = 5000.0;

	private int _lastTick;

	private readonly Action _changed;

	private string _code = "";

	private string _url = "https://api.augl.net/v1/glitched";

	private HashSet<string> _glitched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public static readonly HashSet<string> Fakes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private bool _asking;

	private int _askedAt;

	private bool _haveList;

	private bool _reachable = true;

	private int _blankSince;

	private const int BlankGraceMs = 45000;

	private const double IdleAskMs = 30000.0;

	private static volatile Dictionary<string, string> _places = new Dictionary<string, string>();

	private static readonly Dictionary<string, long> _pings = new Dictionary<string, long>();

	private static readonly Dictionary<string, DateTime> _pingedAt = new Dictionary<string, DateTime>();

	private static readonly HashSet<string> _pinging = new HashSet<string>();

	private static readonly Dictionary<string, int> _failed = new Dictionary<string, int>();

	public bool Confirmed
	{
		get
		{
			if (_haveList && _code.Length > 0)
			{
				return Listed(_code);
			}
			return false;
		}
	}

	public IEnumerable<string> Servers => _glitched;

	public bool Answered => _haveList;

	public bool Running => _running;

	public int GlitchedCount => _glitched.Count;

	public void DropFakes()
	{
		HashSet<string> hashSet = new HashSet<string>(_glitched, StringComparer.OrdinalIgnoreCase);
		hashSet.ExceptWith(Fakes);
		_glitched = hashSet;
	}

	public static void SetFakes(string csv)
	{
		Fakes.Clear();
		string[] array = (csv ?? "").Split(new char[3] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			Fakes.Add(text.Trim());
		}
	}

	public GlitchList(Action changed)
	{
		_changed = changed;
	}

	// Called every frame by the farm client; asks again on the interval while watching.
	public void Tick()
	{
		if (_running && Environment.TickCount - _lastTick >= _intervalMs)
		{
			_lastTick = Environment.TickCount;
			Ask();
		}
	}

	public bool IsGlitched(string code)
	{
		return Listed((code ?? "").Trim().ToUpperInvariant());
	}

	private bool Listed(string code)
	{
		if (!_glitched.Contains(Server(code)))
		{
			return _glitched.Contains(code);
		}
		return true;
	}

	public static string Server(string code)
	{
		string text = (code ?? "").Trim().ToUpperInvariant();
		if (text.Length > 4)
		{
			return text.Substring(text.Length - 4);
		}
		return text;
	}

	public void Watch(string code, string url, int everySeconds)
	{
		string text = (code ?? "").Trim().ToUpperInvariant();
		string text2 = (string.IsNullOrWhiteSpace(url) ? "https://api.augl.net/v1/glitched" : url.Trim());
		bool flag = text2 != _url;
		_url = text2;
		_intervalMs = Math.Max(2, (everySeconds <= 0) ? 10 : everySeconds) * 1000.0;
		if (text.Length == 0)
		{
			if (_blankSince == 0)
			{
				_blankSince = Environment.TickCount;
			}
			if (_code.Length <= 0 || Environment.TickCount - _blankSince >= 45000)
			{
				Stop();
				double num = Math.Max(_intervalMs, 30000.0);
				if (_askedAt == 0 || !((double)(Environment.TickCount - _askedAt) < num))
				{
					Ask();
				}
			}
			return;
		}
		_blankSince = 0;
		bool num2 = !_running;
		bool flag2 = text != _code;
		_code = text;
		if (num2)
		{
			_running = true;
			_lastTick = Environment.TickCount;
		}
		if (num2 || flag2 || flag)
		{
			Ask();
			return;
		}
		double num3 = _intervalMs * 2.0;
		if (_askedAt == 0 || !((double)(Environment.TickCount - _askedAt) < num3))
		{
			Ask();
		}
	}

	public void Stop()
	{
		_running = false;
		if (_code.Length != 0)
		{
			_code = "";
			_blankSince = 0;
			_changed?.Invoke();
		}
	}

	private async void Ask()
	{
		if (_asking || _url.Length == 0)
		{
			return;
		}
		_asking = true;
		_askedAt = Environment.TickCount;
		if (_askedAt == 0)
		{
			_askedAt = 1;
		}
		bool before = Confirmed;
		bool moved = false;
		try
		{
			HashSet<string> hashSet = Read(await Http.GetStringAsync(_url).ConfigureAwait(continueOnCapturedContext: false));
			if (hashSet != null)
			{
				hashSet.ExceptWith(Fakes);
				moved = !_haveList || !hashSet.SetEquals(_glitched);
				_glitched = hashSet;
				_haveList = true;
			}
			_reachable = true;
		}
		catch (Exception)
		{
			_reachable = false;
		}
		finally
		{
			_asking = false;
		}
		if (moved || Confirmed != before)
		{
			_changed?.Invoke();
		}
	}

	private static HashSet<string> Read(string body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement jsonElement = jsonDocument.RootElement;
			if (jsonElement.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item in jsonElement.EnumerateObject())
				{
					if (item.Value.ValueKind == JsonValueKind.Array)
					{
						jsonElement = item.Value;
						break;
					}
				}
			}
			if (jsonElement.ValueKind != JsonValueKind.Array)
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (JsonElement item2 in jsonElement.EnumerateArray())
			{
				if (item2.ValueKind == JsonValueKind.String)
				{
					Add(hashSet, item2.GetString());
				}
				else
				{
					if (item2.ValueKind != JsonValueKind.Object)
					{
						continue;
					}
					string text = null;
					long value = -1L;
					long value2 = -1L;
					foreach (JsonProperty item3 in item2.EnumerateObject())
					{
						if (string.Equals(item3.Name, "code", StringComparison.OrdinalIgnoreCase))
						{
							if (item3.Value.ValueKind == JsonValueKind.String)
							{
								text = item3.Value.GetString();
							}
						}
						else if (string.Equals(item3.Name, "ip", StringComparison.OrdinalIgnoreCase))
						{
							if (item3.Value.ValueKind == JsonValueKind.Number)
							{
								item3.Value.TryGetInt64(out value);
							}
						}
						else if (string.Equals(item3.Name, "port", StringComparison.OrdinalIgnoreCase) && item3.Value.ValueKind == JsonValueKind.Number)
						{
							item3.Value.TryGetInt64(out value2);
						}
					}
					if (text != null)
					{
						Add(hashSet, text);
						if (value >= 0 && value2 > 0)
						{
							dictionary[text.Trim().ToUpperInvariant()] = Dotted(value) + ":" + value2;
						}
					}
				}
			}
			_places = dictionary;
			return hashSet;
		}
		catch (Exception)
		{
			return null;
		}
	}

	public static string Dotted(long ip)
	{
		return (ip & 0xFF) + "." + ((ip >> 8) & 0xFF) + "." + ((ip >> 16) & 0xFF) + "." + ((ip >> 24) & 0xFF);
	}

	public static string Dotted(string text)
	{
		string text2 = (text ?? "").Trim();
		if (text2.IndexOf('.') >= 0)
		{
			return text2;
		}
		if (!long.TryParse(text2, out var result) || result < 0)
		{
			return null;
		}
		return Dotted(result);
	}

	public static List<string> PlacesOf(IEnumerable<string> codes)
	{
		Dictionary<string, string> places = _places;
		List<string> list = new List<string>();
		foreach (string code in codes)
		{
			if (places.TryGetValue((code ?? "").Trim().ToUpperInvariant(), out var value))
			{
				list.Add(value);
			}
		}
		list.Sort(StringComparer.Ordinal);
		return list;
	}

	public static List<string> Nearest(List<string> places)
	{
		List<KeyValuePair<string, long>> list = new List<KeyValuePair<string, long>>();
		lock (_pings)
		{
			foreach (string place in places)
			{
				string ip = place.Split(':')[0];
				if ((!_pingedAt.TryGetValue(ip, out var value) || !((DateTime.UtcNow - value).TotalMinutes < 10.0)) && _pinging.Add(ip))
				{
					Task.Run(delegate
					{
						Measure(ip);
					});
				}
				if (_pings.TryGetValue(ip, out var value2) && value2 >= 0)
				{
					list.Add(new KeyValuePair<string, long>(place, value2));
				}
			}
		}
		if (list.Count == 0)
		{
			return places;
		}
		long best = list.Min((KeyValuePair<string, long> k) => k.Value);
		return (from k in list
			where k.Value <= best + 25
			select k.Key).ToList();
	}

	public static List<string> Unanswered(List<string> places)
	{
		List<string> list = new List<string>();
		long num = long.MaxValue;
		lock (_pings)
		{
			foreach (string place in places)
			{
				string key = place.Split(':')[0];
				if (_pings.TryGetValue(key, out var value))
				{
					if (value >= 0)
					{
						num = Math.Min(num, value);
					}
					else
					{
						list.Add(place);
					}
				}
			}
		}
		if (num == long.MaxValue || num <= 80)
		{
			return new List<string>();
		}
		return list;
	}

	public static long PingTo(string ip)
	{
		lock (_pings)
		{
			long value;
			return _pings.TryGetValue(ip, out value) ? value : (-1);
		}
	}

	private static void Measure(string ip)
	{
		long num = -1L;
		try
		{
			using Ping ping = new Ping();
			long num2 = 0L;
			int num3 = 0;
			for (int i = 0; i < 6; i++)
			{
				PingReply pingReply = ping.Send(ip, 1500);
				if (pingReply != null && pingReply.Status == IPStatus.Success)
				{
					num2 += pingReply.RoundtripTime;
					num3++;
				}
			}
			if (num3 >= 3)
			{
				num = (long)Math.Round((double)num2 / (double)num3);
			}
		}
		catch
		{
		}
		lock (_pings)
		{
			_pingedAt[ip] = DateTime.UtcNow;
			_pinging.Remove(ip);
			_failed.TryGetValue(ip, out var value);
			long value3;
			if (num >= 0)
			{
				_pings[ip] = ((_pings.TryGetValue(ip, out var value2) && value2 >= 0) ? ((value2 + num + 1) / 2) : num);
				_failed[ip] = 0;
			}
			else if (_pings.TryGetValue(ip, out value3) && value3 >= 0 && value < 2)
			{
				_failed[ip] = value + 1;
			}
			else
			{
				_pings[ip] = -1L;
				_failed[ip] = value + 1;
			}
		}
	}

	public static string CodeAt(string address, int port)
	{
		string text = address + ":" + port;
		foreach (KeyValuePair<string, string> place in _places)
		{
			if (place.Value == text)
			{
				return place.Key;
			}
		}
		return null;
	}

	public static string ListedOn(string address)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, string> place in _places)
		{
			if (place.Value.StartsWith(address + ":", StringComparison.Ordinal))
			{
				list.Add(place.Value.Substring(address.Length + 1) + " (" + place.Key + ")");
			}
		}
		list.Sort(StringComparer.Ordinal);
		return string.Join(", ", list);
	}

	private static void Add(HashSet<string> into, string code)
	{
		string text = (code ?? "").Trim().ToUpperInvariant();
		if (text.Length > 0)
		{
			into.Add(text);
		}
	}

	public string Explain()
	{
		if (!Running)
		{
			return "Glitch check idle, not in a lobby.";
		}
		if (!_haveList)
		{
			if (!_reachable)
			{
				return "The glitched-server list could not be reached.";
			}
			return "Asking for the glitched-server list...";
		}
		string text = (_reachable ? "" : " (the list is not answering; this is the last one it gave.)");
		if (!Confirmed)
		{
			return "Server " + Server(_code) + " is not listed: " + _glitched.Count + " glitched servers right now." + text;
		}
		return "Server " + Server(_code) + " is listed as glitched, and every lobby on it is." + text;
	}
}
