using MongoDB.Driver;
using MongoDB.Bson.Serialization.Conventions;

namespace bb.db;

public class MongoService
{
    public const string DefaultConnectionString = "mongodb://localhost:27017";
    public const string DefaultDatabaseName = "bbdb";
    public const string ConnectionStringEnvironmentVariable = "ConnectionString";
    public const string DatabaseNameEnvironmentVariable = "MONGODB_DATABASE";

    private readonly IMongoDatabase _database;

    static MongoService()
    {
        var conventions = new ConventionPack { new CamelCaseElementNameConvention() };
        ConventionRegistry.Register("bb.camelCase", conventions, _ => true);
    }

    public MongoService()
        : this(ResolveConnectionString(), ResolveDatabaseName())
    {
    }

    public MongoService(string connectionString, string databaseName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);
    }

    public IMongoCollection<T> GetCollection<T>(string collectionName)
    {
        return _database.GetCollection<T>(collectionName);
    }

    public static string ResolveConnectionString() =>
        FirstNonEmpty(
            Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable),
            Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING"),
            DefaultConnectionString);

    public static string ResolveDatabaseName() =>
        FirstNonEmpty(
            Environment.GetEnvironmentVariable(DatabaseNameEnvironmentVariable),
            DefaultDatabaseName);

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }
}
