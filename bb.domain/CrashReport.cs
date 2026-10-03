namespace bb.domain;

/// <summary>
/// Crash or unexpected failure reported by an agent or ingested via the API.
/// </summary>
public record CrashReport
{
    public required Guid Id { get; set; }
    public Guid? JobId { get; set; }
    public string AgentHost { get; set; } = "";
    public required string Message { get; set; }
    public string? StackTrace { get; set; }
    public string Source { get; set; } = "api";
    public DateTime OccurredAt { get; set; }
    public DateTime ReceivedAt { get; set; }
}
