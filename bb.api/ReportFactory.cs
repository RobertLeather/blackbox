using System.Text;
using System.Text.Json;
using bb.domain;

namespace bb.api;

public class ReportFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly bb.db.ReportTable _reports;
    private readonly JobFactory _jobs;

    public ReportFactory(bb.db.ReportTable reports, JobFactory jobs)
    {
        _reports = reports;
        _jobs = jobs;
    }

    public IReadOnlyList<Report> GetAll() => _reports.GetAll();

    public Report? GetById(Guid reportId) => _reports.GetById(reportId);

    public Report Generate(GenerateReportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var detail = _jobs.GetDetail(request.JobId)
            ?? throw new InvalidOperationException($"Job '{request.JobId}' was not found.");

        var title = string.IsNullOrWhiteSpace(request.Title)
            ? $"Report for {detail.Job.Name}"
            : request.Title.Trim();

        var summary = BuildSummary(detail);
        var content = BuildContent(detail, request.Format);

        var report = new Report
        {
            Id = Guid.NewGuid(),
            Title = title,
            JobId = detail.Job.Id,
            GeneratedByUserId = request.GeneratedByUserId,
            Format = request.Format,
            Summary = summary,
            Content = content,
            GeneratedAt = DateTime.UtcNow,
        };

        _reports.Create(report);
        return report;
    }

    public Report? Update(Guid reportId, Report report)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (_reports.GetById(reportId) is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(report.Title))
        {
            throw new InvalidOperationException("Report title is required.");
        }

        _reports.Update(reportId, report);
        return report;
    }

    public bool Delete(Guid reportId)
    {
        if (_reports.GetById(reportId) is null)
        {
            return false;
        }

        _reports.Delete(reportId);
        return true;
    }

    private static string BuildSummary(JobDetail detail)
    {
        var resultStatus = detail.Result?.Status.ToString() ?? "none";
        var error = detail.Error is null ? "none" : detail.Error.Message;
        return $"Job {detail.Job.Id} status={detail.Job.Status}; result={resultStatus}; error={error}";
    }

    private static string BuildContent(JobDetail detail, ReportFormat format) => format switch
    {
        ReportFormat.Text => BuildText(detail),
        ReportFormat.Html => BuildHtml(detail),
        _ => JsonSerializer.Serialize(detail, JsonOptions),
    };

    private static string BuildText(JobDetail detail)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Report: {detail.Job.Name}");
        builder.AppendLine($"JobId: {detail.Job.Id}");
        builder.AppendLine($"Status: {detail.Job.Status}");
        builder.AppendLine($"CreatedAt: {detail.Job.CreatedAt:u}");
        builder.AppendLine();

        if (detail.Result is { } result)
        {
            builder.AppendLine($"Result status: {result.Status}");
            builder.AppendLine($"CompletedAt: {result.CompletedAt:u}");
            foreach (var step in result.Steps.OrderBy(step => step.StepNumber))
            {
                builder.AppendLine($"--- Step {step.StepNumber} (exit {step.ExitCode}) ---");
                builder.AppendLine(step.Stdout);
                if (!string.IsNullOrWhiteSpace(step.Stderr))
                {
                    builder.AppendLine("stderr:");
                    builder.AppendLine(step.Stderr);
                }
            }
        }

        if (detail.Error is { } error)
        {
            builder.AppendLine("Error:");
            builder.AppendLine(error.Message);
            if (!string.IsNullOrWhiteSpace(error.StackTrace))
            {
                builder.AppendLine(error.StackTrace);
            }
        }

        return builder.ToString();
    }

    private static string BuildHtml(JobDetail detail)
    {
        var body = System.Net.WebUtility.HtmlEncode(BuildText(detail)).Replace("\n", "<br/>\n");
        return $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"/><title>{System.Net.WebUtility.HtmlEncode(detail.Job.Name)}</title></head><body><pre>{body}</pre></body></html>";
    }
}
