using MongoDB.Driver;

namespace bb.test;

[TestClass]
public sealed class UserTableTests
{
    [TestMethod]
    public void GetAll_returns_empty_list_when_collection_is_empty()
    {
        var collection = new RecordedMongoCollection<bb.domain.User>([]);
        var table = new bb.db.UserTable(collection.Object);

        var result = table.GetAll();

        Assert.IsNotNull(result);
        Assert.IsEmpty(result);
        Assert.AreSame(Builders<bb.domain.User>.Filter.Empty, collection.Filter);
        Assert.IsNull(collection.Options?.Limit);
    }

    [TestMethod]
    public void GetAll_returns_all_items_when_collection_has_items()
    {
        var users = new List<bb.domain.User>
        {
            new() { Id = Guid.NewGuid(), Email = "alice@example.com", FirstName = "Alice", LastName = "Smith", IsActive = true },
            new() { Id = Guid.NewGuid(), Email = "bob@example.com", FirstName = "Bob", LastName = "Jones", IsActive = false },
        };
        var collection = new RecordedMongoCollection<bb.domain.User>(users);
        var table = new bb.db.UserTable(collection.Object);

        var result = table.GetAll();

        Assert.IsNotNull(result);
        Assert.HasCount(2, result);
        CollectionAssert.AreEqual(users, result.ToList());
        Assert.AreSame(Builders<bb.domain.User>.Filter.Empty, collection.Filter);
        Assert.IsNull(collection.Options?.Limit);
    }

    [TestMethod]
    public void GetByEmail_returns_user_when_found()
    {
        var email = "alice@example.com";
        var user = new bb.domain.User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FirstName = "Alice",
            LastName = "Smith",
            IsActive = true
        };
        var collection = new RecordedMongoCollection<bb.domain.User>([user]);
        var table = new bb.db.UserTable(collection.Object);

        var result = table.GetByEmail(email);

        Assert.IsNotNull(result);
        Assert.AreEqual(email, result.Email);
        Assert.AreEqual("Alice", result.FirstName);
        Assert.AreEqual("Smith", result.LastName);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.User>.AssertPredicate(
            collection.Filter,
            user,
            new() { Id = Guid.NewGuid(), Email = "bob@example.com", FirstName = "Bob", LastName = "Jones", IsActive = false });
    }

    [TestMethod]
    public void GetByEmail_returns_null_when_not_found()
    {
        var email = "nobody@example.com";
        var collection = new RecordedMongoCollection<bb.domain.User>([]);
        var table = new bb.db.UserTable(collection.Object);

        var result = table.GetByEmail(email);

        Assert.IsNull(result);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.User>.AssertPredicate(
            collection.Filter,
            new() { Id = Guid.NewGuid(), Email = email, FirstName = "Missing", LastName = "Person", IsActive = false },
            new() { Id = Guid.NewGuid(), Email = "other@example.com", FirstName = "Other", LastName = "Person", IsActive = true });
    }
}
