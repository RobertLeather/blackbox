using MongoDB.Driver;
using Moq;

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

    [TestMethod]
    public void GetById_returns_user_when_found()
    {
        var id = Guid.NewGuid();
        var user = new bb.domain.User
        {
            Id = id,
            Email = "alice@example.com",
            FirstName = "Alice",
            LastName = "Smith",
            IsActive = true,
        };
        var collection = new RecordedMongoCollection<bb.domain.User>([user]);
        var table = new bb.db.UserTable(collection.Object);

        var result = table.GetById(id);

        Assert.IsNotNull(result);
        Assert.AreEqual(id, result.Id);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.User>.AssertPredicate(
            collection.Filter,
            user,
            new() { Id = Guid.NewGuid(), Email = "bob@example.com", FirstName = "Bob", LastName = "Jones", IsActive = false });
    }

    [TestMethod]
    public void GetById_returns_null_when_not_found()
    {
        var id = Guid.NewGuid();
        var collection = new RecordedMongoCollection<bb.domain.User>([]);
        var table = new bb.db.UserTable(collection.Object);

        var result = table.GetById(id);

        Assert.IsNull(result);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.User>.AssertPredicate(
            collection.Filter,
            new() { Id = id, Email = "match@example.com", FirstName = "Match", LastName = "User", IsActive = true },
            new() { Id = Guid.NewGuid(), Email = "other@example.com", FirstName = "Other", LastName = "User", IsActive = false });
    }

    [TestMethod]
    public void Create_inserts_user_and_assigns_defaults()
    {
        var user = new bb.domain.User
        {
            Id = Guid.Empty,
            Email = "new@example.com",
            FirstName = "New",
            LastName = "User",
            IsActive = true,
        };
        bb.domain.User? inserted = null;
        var collection = new Mock<IMongoCollection<bb.domain.User>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<bb.domain.User>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<bb.domain.User, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        var table = new bb.db.UserTable(collection.Object);
        table.Create(user);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.Id);
        Assert.AreNotEqual(default, inserted.CreatedAt);
        Assert.AreEqual("new@example.com", inserted.Email);
    }

    [TestMethod]
    public void Update_replaces_user_with_route_id()
    {
        var id = Guid.NewGuid();
        var user = new bb.domain.User
        {
            Id = Guid.NewGuid(),
            Email = "updated@example.com",
            FirstName = "Updated",
            LastName = "User",
            IsActive = false,
        };
        bb.domain.User? replaced = null;
        FilterDefinition<bb.domain.User>? filter = null;

        var collection = new Mock<IMongoCollection<bb.domain.User>>();
        collection
            .Setup(c => c.ReplaceOne(
                It.IsAny<FilterDefinition<bb.domain.User>>(),
                It.IsAny<bb.domain.User>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<bb.domain.User>, bb.domain.User, ReplaceOptions, CancellationToken>((f, item, _, _) =>
            {
                filter = f;
                replaced = item;
            });

        var table = new bb.db.UserTable(collection.Object);
        table.Update(id, user);

        Assert.IsNotNull(replaced);
        Assert.AreEqual(id, replaced.Id);
        RecordedMongoCollection<bb.domain.User>.AssertPredicate(
            filter,
            new() { Id = id, Email = "match@example.com", FirstName = "Match", LastName = "User", IsActive = true },
            new() { Id = Guid.NewGuid(), Email = "other@example.com", FirstName = "Other", LastName = "User", IsActive = false });
    }

    [TestMethod]
    public void Delete_removes_user_by_id()
    {
        var id = Guid.NewGuid();
        FilterDefinition<bb.domain.User>? filter = null;
        var collection = new Mock<IMongoCollection<bb.domain.User>>();
        collection
            .Setup(c => c.DeleteOne(It.IsAny<FilterDefinition<bb.domain.User>>(), It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<bb.domain.User>, CancellationToken>((f, _) => filter = f);

        var table = new bb.db.UserTable(collection.Object);
        table.Delete(id);

        RecordedMongoCollection<bb.domain.User>.AssertPredicate(
            filter,
            new() { Id = id, Email = "match@example.com", FirstName = "Match", LastName = "User", IsActive = true },
            new() { Id = Guid.NewGuid(), Email = "other@example.com", FirstName = "Other", LastName = "User", IsActive = false });
    }
}
