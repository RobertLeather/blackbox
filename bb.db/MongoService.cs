using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace bb.db;

public class MongoService
{
    internal const string ConnectionString = "mongodb://localhost:27017";
    internal const string DatabaseName = "bbdb";
    internal const string TaskCollectionName = "tasktable";

    public IMongoDatabase Database { get; }

    static MongoService()
    {
        MongoConfigurator.EnsureConfigured();
    }

    public MongoService()
    {
        var client = new MongoClient(ConnectionString);
        Database = client.GetDatabase(DatabaseName);
    }
}

internal static class MongoConfigurator
{
    private static int _configured;

    internal static void EnsureConfigured()
    {
        if (Interlocked.Exchange(ref _configured, 1) == 1)
        {
            return;
        }

        BsonSerializer.RegisterSerializer(new GuidSerializer(BsonType.String));
        ConventionRegistry.Register(
            "bb",
            new ConventionPack
            {
                new CamelCaseElementNameConvention(),
                new IgnoreExtraElementsConvention(true)
            },
            _ => true);
    }
}
