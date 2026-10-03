using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class LicenseTable : IMongoDbBase<License>
{
    private readonly IMongoCollection<License> _licenses;

    public LicenseTable(MongoService mongoService)
    {
        _licenses = mongoService.GetCollection<License>("licensetable");
    }

    internal LicenseTable(IMongoCollection<License> licenses)
    {
        _licenses = licenses;
    }

    public void Create(License item)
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

        _licenses.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _licenses.DeleteOne(license => license.Id == id);
    }

    public IReadOnlyList<License> GetAll()
    {
        return _licenses.Find(Builders<License>.Filter.Empty).ToList();
    }

    public License? GetById(Guid id)
    {
        return _licenses.Find(license => license.Id == id).FirstOrDefault();
    }

    public License? GetByKey(string key)
    {
        return _licenses.Find(license => license.Key == key).FirstOrDefault();
    }

    public void Update(Guid id, License item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _licenses.ReplaceOne(license => license.Id == id, item);
    }
}
