using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class UserTable : IMongoDbBase<bb.domain.User>
{
    private readonly IMongoCollection<bb.domain.User> _users;

    public UserTable(MongoService mongoService)
    {
        _users = mongoService.GetCollection<bb.domain.User>("usertable");
    }

    internal UserTable(IMongoCollection<bb.domain.User> users)
    {
        _users = users;
    }

    public void Create(User item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Id == Guid.Empty)
        {
            item.Id = Guid.NewGuid();
        }

        if (item.CreatedAt == default)
        {
            item.CreatedAt = DateTime.UtcNow;
        }

        _users.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _users.DeleteOne(user => user.Id == id);
    }

    public IReadOnlyList<bb.domain.User> GetAll()
    {
        return _users.Find(Builders<bb.domain.User>.Filter.Empty).ToList();
    }

    public bb.domain.User? GetByEmail(string email)
    {
        return _users.Find(user => user.Email == email).FirstOrDefault();
    }

    public User? GetById(Guid id)
    {
        return _users.Find(user => user.Id == id).FirstOrDefault();
    }

    public void Update(Guid id, User item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _users.ReplaceOne(user => user.Id == id, item);
    }
}
