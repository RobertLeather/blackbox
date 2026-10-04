using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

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
        // Seed scripts store Guids as strings; Mongo also adds ObjectId _id on each doc.
        BsonSerializer.RegisterSerializer(new GuidSerializer(BsonType.String));
        var conventions = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreExtraElementsConvention(true),
        };
        ConventionRegistry.Register("bb.camelCase", conventions, _ => true);

        // Domain Id properties map to element "id", not Mongo's ObjectId _id.
        RegisterIdElementMap<bb.domain.User>(user => user.Id);
        RegisterIdElementMap<bb.domain.Package>(package => package.Id);
        RegisterIdElementMap<bb.domain.License>(license => license.Id);
        RegisterIdElementMap<bb.domain.Report>(report => report.Id);
        RegisterIdElementMap<bb.domain.CrashReport>(crashReport => crashReport.Id);
        RegisterIdElementMap<bb.domain.ScheduleTrigger>(trigger => trigger.Id);
        RegisterIdElementMap<bb.domain.Job>(job => job.Id);
        RegisterIdElementMap<bb.domain.JobResult>(result => result.Id);
        RegisterIdElementMap<bb.domain.JobError>(error => error.Id);
        RegisterIdElementMap<bb.domain.JobStep>(step => step.Id);
    }

    private static void RegisterIdElementMap<T>(System.Linq.Expressions.Expression<Func<T, object>> idMember)
    {
        if (BsonClassMap.IsClassMapRegistered(typeof(T)))
        {
            return;
        }

        BsonClassMap.RegisterClassMap<T>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
            cm.MapMember(idMember).SetElementName("id");
            cm.SetIdMember(null!);
        });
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
