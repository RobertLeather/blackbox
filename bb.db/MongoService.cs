using MongoDB.Driver;
using MongoDB.Bson.Serialization.Conventions;
using System.Collections.Generic;

namespace bb.db;

public class MongoService
{
    private readonly IMongoDatabase _database;

    private static string ConnectionString = "mongodb://localhost:27017";

    private static string DatabaseName = "bbdb";

    static MongoService()
    {
        var conventions = new ConventionPack { new CamelCaseElementNameConvention() };
        ConventionRegistry.Register("bb.camelCase", conventions, _ => true);
    }

    public MongoService()
    {
        var client = new MongoClient(ConnectionString);

        _database = client.GetDatabase(DatabaseName);
    }

    public IMongoCollection<T> GetCollection<T>(string collectionName)
    {
        return _database.GetCollection<T>(collectionName);
    }
}
