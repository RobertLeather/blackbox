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
        throw new NotImplementedException();
    }

    public void Delete(Guid id)
    {
        throw new NotImplementedException();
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
        throw new NotImplementedException();
    }

    public void Update(Guid id, User item)
    {
        throw new NotImplementedException();
    }

    User IMongoDbBase<User>.GetAll()
    {
        throw new NotImplementedException();
    }
}