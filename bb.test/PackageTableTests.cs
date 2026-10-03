using bb.domain;
using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class PackageTableTests
{
    [TestMethod]
    public void GetAll_returns_packages()
    {
        var packages = new List<Package>
        {
            new() { Id = Guid.NewGuid(), Name = "nmap", Version = "1.0.0" },
        };
        var collection = new RecordedMongoCollection<Package>(packages);
        var table = new bb.db.PackageTable(collection.Object);

        var result = table.GetAll();

        Assert.HasCount(1, result);
        Assert.AreEqual("nmap", result[0].Name);
    }

    [TestMethod]
    public void Create_assigns_id_and_created_at()
    {
        var package = new Package { Id = Guid.Empty, Name = "new-package" };
        Package? inserted = null;
        var collection = new Mock<IMongoCollection<Package>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<Package>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<Package, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        new bb.db.PackageTable(collection.Object).Create(package);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.Id);
        Assert.AreNotEqual(default, inserted.CreatedAt);
    }
}
