namespace CatCafe.Contracts.Observability;

public static class CorrelationContext
{
    public const string HeaderName = "x-correlation-id";
    public const string BaggageKey = "correlation_id";
    public const string LogPropertyName = "CorrelationId";

    private static readonly AsyncLocal<string?> CurrentCorrelationId = new();

    public static string? Current
    {
        get => CurrentCorrelationId.Value;
        set => CurrentCorrelationId.Value = value;
    }

    public static IDisposable Push(string? correlationId)
    {
        var previous = CurrentCorrelationId.Value;
        CurrentCorrelationId.Value = correlationId;
        return new Scope(previous);
    }

    private sealed class Scope(string? previous) : IDisposable
    {
        public void Dispose()
        {
            CurrentCorrelationId.Value = previous;
        }
    }
}
