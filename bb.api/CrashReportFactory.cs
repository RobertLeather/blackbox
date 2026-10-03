namespace bb.api;

public class CrashReportFactory
{
    private readonly bb.db.CrashReportTable _crashReports;

    public CrashReportFactory(bb.db.CrashReportTable crashReports)
    {
        _crashReports = crashReports;
    }

    public IReadOnlyList<bb.domain.CrashReport> GetAll() => _crashReports.GetAll();

    public bb.domain.CrashReport? GetById(Guid crashReportId) => _crashReports.GetById(crashReportId);

    public bb.domain.CrashReport Ingest(bb.domain.CrashReport crashReport)
    {
        ArgumentNullException.ThrowIfNull(crashReport);
        if (string.IsNullOrWhiteSpace(crashReport.Message))
        {
            throw new InvalidOperationException("Crash report message is required.");
        }

        if (string.IsNullOrWhiteSpace(crashReport.Source))
        {
            crashReport.Source = "api";
        }

        _crashReports.Create(crashReport);
        return crashReport;
    }

    public bool Delete(Guid crashReportId)
    {
        if (_crashReports.GetById(crashReportId) is null)
        {
            return false;
        }

        _crashReports.Delete(crashReportId);
        return true;
    }
}
