using bb.domain;
using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class JobTableTests
{
    [TestMethod]
    public void GetAll_returns_jobs()
    {
        var jobs = new List<Job>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "one",
                CreatedAt = DateTime.UtcNow,
                TaskId = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                Status = JobStatus.Queued,
            },
        };
        var collection = new RecordedMongoCollection<Job>(jobs);
        var table = new bb.db.JobTable(collection.Object);

        var result = table.GetAll();

        Assert.HasCount(1, result);
        Assert.AreEqual(jobs[0].Id, result[0].Id);
    }

    [TestMethod]
    public void GetById_returns_matching_job()
    {
        var id = Guid.NewGuid();
        var job = new Job
        {
            Id = id,
            Name = "found",
            CreatedAt = DateTime.UtcNow,
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Status = JobStatus.Running,
        };
        var collection = new RecordedMongoCollection<Job>([job]);
        var table = new bb.db.JobTable(collection.Object);

        var result = table.GetById(id);

        Assert.IsNotNull(result);
        Assert.AreEqual(JobStatus.Running, result.Status);
    }

    [TestMethod]
    public void Create_inserts_job()
    {
        var job = new Job
        {
            Id = Guid.NewGuid(),
            Name = "create-me",
            CreatedAt = DateTime.UtcNow,
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Status = JobStatus.Queued,
        };

        Job? inserted = null;
        var collection = new Mock<IMongoCollection<Job>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<Job>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<Job, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        var table = new bb.db.JobTable(collection.Object);
        table.Create(job);

        Assert.IsNotNull(inserted);
        Assert.AreEqual(job.Id, inserted.Id);
    }
}
