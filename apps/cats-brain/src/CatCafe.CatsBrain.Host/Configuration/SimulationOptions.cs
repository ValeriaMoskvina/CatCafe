namespace CatCafe.CatsBrain.Host.Configuration;

public class SimulationOptions
{
    public const string SectionName = "Simulation";

    public int TickIntervalMs { get; init; } = 500;
}
