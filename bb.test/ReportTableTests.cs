using bb.domain;
using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class ReportTableTests
{
    [TestMethod]
    public void GetByJobId_filters_by_job_id()
    {
        var jobId = Guid.NewGuid();
        var match = new Report { Id = Guid.NewGuid(), Title = "one", JobId = jobId, Content = "{}" };
        var other = new Report { Id = Guid.NewGuid(), Title = "two", JobId = Guid.NewGuid(), Content = "{}" };
        var collection = new RecordedMongoCollection<Report>([match, other]);
        var table = new bb.db.ReportTable(collection.Object);

        _ = table.GetByJobId(jobId);

        RecordedMongoCollection<Report>.AssertPredicate(collection.Filter, match, other);
    }

    [TestMethod]
    public void Create_assigns_defaults()
    {
        var report = new Report { Id = Guid.Empty, Title = "generated", Content = "body" };
        Report? inserted = null;
        var collection = new Mock<IMongoCollection<Report>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<Report>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<Report, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        new bb.db.ReportTable(collection.Object).Create(report);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.Id);
        Assert.AreNotEqual(default, inserted.GeneratedAt);
    }
}
