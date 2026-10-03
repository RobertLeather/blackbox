namespace bb.domain;

public enum ReportFormat
{
    Json = 0,
    Text = 1,
    Html = 2,
}

/// <summary>
/// Generated report artifact, usually produced from a completed job.
/// </summary>
public record Report
{
    public required Guid Id { get; set; }
    public required string Title { get; set; }
    public Guid? JobId { get; set; }
    public Guid? GeneratedByUserId { get; set; }
    public ReportFormat Format { get; set; } = ReportFormat.Json;
    public string Summary { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime GeneratedAt { get; set; }
}
