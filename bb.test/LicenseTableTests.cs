using bb.domain;
using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class LicenseTableTests
{
    [TestMethod]
    public void GetByKey_returns_matching_license()
    {
        var license = new License
        {
            Id = Guid.NewGuid(),
            Key = "KEY-1",
            ProductName = "PoC",
        };
        var collection = new RecordedMongoCollection<License>([license]);
        var table = new bb.db.LicenseTable(collection.Object);

        var result = table.GetByKey("KEY-1");

        Assert.IsNotNull(result);
        Assert.AreEqual(license.Id, result.Id);
        Assert.AreEqual(1, collection.Options?.Limit);
    }

    [TestMethod]
    public void Create_inserts_license()
    {
        var license = new License { Id = Guid.Empty, Key = "KEY-2", ProductName = "PoC" };
        License? inserted = null;
        var collection = new Mock<IMongoCollection<License>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<License>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<License, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        new bb.db.LicenseTable(collection.Object).Create(license);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.Id);
        Assert.AreEqual("KEY-2", inserted.Key);
    }
}
