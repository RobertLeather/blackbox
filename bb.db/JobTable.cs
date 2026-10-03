using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class JobTable : IMongoDbBase<Job>
{
    private readonly IMongoCollection<Job> _jobs;

    public JobTable(MongoService mongoService)
    {
        _jobs = mongoService.GetCollection<Job>("jobtable");
    }

    internal JobTable(IMongoCollection<Job> jobs)
    {
        _jobs = jobs;
    }

    public void Create(Job item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _jobs.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _jobs.DeleteOne(job => job.Id == id);
    }

    public IReadOnlyList<Job> GetAll()
    {
        return _jobs.Find(Builders<Job>.Filter.Empty).ToList();
    }

    public Job? GetById(Guid id)
    {
        return _jobs.Find(job => job.Id == id).FirstOrDefault();
    }

    public void Update(Guid id, Job item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _jobs.ReplaceOne(job => job.Id == id, item);
    }

    public void UpdateStatus(Guid id, JobStatus status)
    {
        var update = Builders<Job>.Update.Set(job => job.Status, status);
        _jobs.UpdateOne(job => job.Id == id, update);
    }

    Job IMongoDbBase<Job>.GetAll()
    {
        throw new NotImplementedException();
    }
}
