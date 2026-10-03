using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class JobResultTable : IMongoDbBase<JobResult>
{
    private readonly IMongoCollection<JobResult> _results;

    public JobResultTable(MongoService mongoService)
    {
        _results = mongoService.GetCollection<JobResult>("jobresulttable");
    }

    internal JobResultTable(IMongoCollection<JobResult> results)
    {
        _results = results;
    }

    public void Create(JobResult item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _results.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _results.DeleteOne(result => result.Id == id);
    }

    public IReadOnlyList<JobResult> GetAll()
    {
        return _results.Find(Builders<JobResult>.Filter.Empty).ToList();
    }

    public JobResult? GetById(Guid id)
    {
        return _results.Find(result => result.Id == id).FirstOrDefault();
    }

    public JobResult? GetByJobId(Guid jobId)
    {
        return _results
            .Find(result => result.JobId == jobId)
            .SortByDescending(result => result.CompletedAt)
            .FirstOrDefault();
    }

    public void Update(Guid id, JobResult item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _results.ReplaceOne(result => result.Id == id, item);
    }

    JobResult IMongoDbBase<JobResult>.GetAll()
    {
        throw new NotImplementedException();
    }
}
