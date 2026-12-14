#nullable disable
namespace BetterAmongUs.Farm.Client;

public sealed class RoutineStep
{
	public string Kind { get; set; } = "leave";

	public string Text { get; set; } = "";

	public int Number { get; set; }

	public int Number2 { get; set; }

	public bool Flag { get; set; }
}
