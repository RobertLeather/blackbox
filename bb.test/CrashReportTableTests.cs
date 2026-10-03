using bb.domain;
using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class CrashReportTableTests
{
    [TestMethod]
    public void GetAll_returns_crash_reports()
    {
        var crashes = new List<CrashReport>
        {
            new() { Id = Guid.NewGuid(), Message = "boom", Source = "agent" },
        };
        var collection = new RecordedMongoCollection<CrashReport>(crashes);
        var table = new bb.db.CrashReportTable(collection.Object);

        var result = table.GetAll();

        Assert.HasCount(1, result);
        Assert.AreEqual("boom", result[0].Message);
    }

    [TestMethod]
    public void Create_assigns_timestamps()
    {
        var crash = new CrashReport { Id = Guid.Empty, Message = "fail" };
        CrashReport? inserted = null;
        var collection = new Mock<IMongoCollection<CrashReport>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<CrashReport>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<CrashReport, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        new bb.db.CrashReportTable(collection.Object).Create(crash);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.Id);
        Assert.AreNotEqual(default, inserted.ReceivedAt);
        Assert.AreEqual(inserted.ReceivedAt, inserted.OccurredAt);
    }
}
