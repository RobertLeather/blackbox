using MongoDB.Driver;
using System.Collections.Generic;

namespace bb.db;

public class MongoService
{
    private readonly IMongoDatabase _database;

    private static string ConnectionString = "mongodb://localhost:27017";

    private static string DatabaseName = "bbdb";

    public MongoService()
    {
        var client = new MongoClient(ConnectionString);

        _database = client.GetDatabase(DatabaseName);
    }
}
