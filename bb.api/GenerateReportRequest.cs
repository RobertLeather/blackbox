using bb.domain;

namespace bb.api;

public record GenerateReportRequest
{
    public required Guid JobId { get; set; }
    public Guid? GeneratedByUserId { get; set; }
    public string? Title { get; set; }
    public ReportFormat Format { get; set; } = ReportFormat.Json;
}
