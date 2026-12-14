#nullable disable
using System.Collections.Generic;

namespace BetterAmongUs.Farm.Client;

public sealed class Routine
{
	public bool DevOnly { get; set; }

	public List<SideStack> Sides { get; set; } = new List<SideStack>();

	public string Name { get; set; } = "";

	public List<RoutineStep> Steps { get; set; } = new List<RoutineStep>();

	public bool AutoArm { get; set; } = true;

	public string Summary { get; set; } = "";

	public int Key { get; set; }
}
