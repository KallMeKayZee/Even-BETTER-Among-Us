#nullable disable
using System.Collections.Generic;

namespace BetterAmongUs.Farm.Client;

public sealed class SideStack
{
	public string Start { get; set; } = "";

	public int Key { get; set; }

	public double X { get; set; } = 460.0;

	public double Y { get; set; } = 60.0;

	public List<RoutineStep> Steps { get; set; } = new List<RoutineStep>();
}
