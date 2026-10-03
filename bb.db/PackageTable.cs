using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class PackageTable : IMongoDbBase<Package>
{
    private readonly IMongoCollection<Package> _packages;

    public PackageTable(MongoService mongoService)
    {
        _packages = mongoService.GetCollection<Package>("packagetable");
    }

    internal PackageTable(IMongoCollection<Package> packages)
    {
        _packages = packages;
    }

    public void Create(Package item)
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

        _packages.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _packages.DeleteOne(package => package.Id == id);
    }

    public IReadOnlyList<Package> GetAll()
    {
        return _packages.Find(Builders<Package>.Filter.Empty).ToList();
    }

    public Package? GetById(Guid id)
    {
        return _packages.Find(package => package.Id == id).FirstOrDefault();
    }

    public void Update(Guid id, Package item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _packages.ReplaceOne(package => package.Id == id, item);
    }
}
