using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class JobErrorTable
{
    private readonly IMongoCollection<JobError> _errors;

    public JobErrorTable(MongoService mongoService)
    {
        _errors = mongoService.GetCollection<JobError>("joberrortable");
    }

    internal JobErrorTable(IMongoCollection<JobError> errors)
    {
        _errors = errors;
    }

    public void Create(JobError item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _errors.InsertOne(item);
    }

    public IReadOnlyList<JobError> GetAll()
    {
        return _errors.Find(Builders<JobError>.Filter.Empty).ToList();
    }

    public JobError? GetById(Guid id)
    {
        return _errors.Find(error => error.Id == id).FirstOrDefault();
    }

    public JobError? GetByJobId(Guid jobId)
    {
        return _errors
            .Find(error => error.JobId == jobId)
            .SortByDescending(error => error.FailedAt)
            .FirstOrDefault();
    }
}
