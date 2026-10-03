using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class CrashReportTable : IMongoDbBase<CrashReport>
{
    private readonly IMongoCollection<CrashReport> _crashReports;

    public CrashReportTable(MongoService mongoService)
    {
        _crashReports = mongoService.GetCollection<CrashReport>("crashreporttable");
    }

    internal CrashReportTable(IMongoCollection<CrashReport> crashReports)
    {
        _crashReports = crashReports;
    }

    public void Create(CrashReport item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Id == Guid.Empty)
        {
            item.Id = Guid.NewGuid();
        }

        if (item.ReceivedAt == default)
        {
            item.ReceivedAt = DateTime.UtcNow;
        }

        if (item.OccurredAt == default)
        {
            item.OccurredAt = item.ReceivedAt;
        }

        _crashReports.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _crashReports.DeleteOne(crashReport => crashReport.Id == id);
    }

    public IReadOnlyList<CrashReport> GetAll()
    {
        return _crashReports.Find(Builders<CrashReport>.Filter.Empty).ToList();
    }

    public CrashReport? GetById(Guid id)
    {
        return _crashReports.Find(crashReport => crashReport.Id == id).FirstOrDefault();
    }

    public IReadOnlyList<CrashReport> GetByJobId(Guid jobId)
    {
        return _crashReports.Find(crashReport => crashReport.JobId == jobId).ToList();
    }

    public void Update(Guid id, CrashReport item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _crashReports.ReplaceOne(crashReport => crashReport.Id == id, item);
    }
}
