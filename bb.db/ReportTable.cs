using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class ReportTable : IMongoDbBase<Report>
{
    private readonly IMongoCollection<Report> _reports;

    public ReportTable(MongoService mongoService)
    {
        _reports = mongoService.GetCollection<Report>("reporttable");
    }

    internal ReportTable(IMongoCollection<Report> reports)
    {
        _reports = reports;
    }

    public void Create(Report item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Id == Guid.Empty)
        {
            item.Id = Guid.NewGuid();
        }

        if (item.GeneratedAt == default)
        {
            item.GeneratedAt = DateTime.UtcNow;
        }

        _reports.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _reports.DeleteOne(report => report.Id == id);
    }

    public IReadOnlyList<Report> GetAll()
    {
        return _reports.Find(Builders<Report>.Filter.Empty).ToList();
    }

    public Report? GetById(Guid id)
    {
        return _reports.Find(report => report.Id == id).FirstOrDefault();
    }

    public IReadOnlyList<Report> GetByJobId(Guid jobId)
    {
        return _reports.Find(report => report.JobId == jobId).ToList();
    }

    public void Update(Guid id, Report item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _reports.ReplaceOne(report => report.Id == id, item);
    }
}
