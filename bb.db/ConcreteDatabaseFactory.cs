using MongoDB.Driver;

namespace bb.db;

public sealed class ConcreteDatabaseFactory : IDatabaseFactory
{
    private readonly IMongoDatabase _database;

    public ConcreteDatabaseFactory()
        : this(new MongoService())
    {
    }

    public ConcreteDatabaseFactory(MongoService mongoService)
    {
        ArgumentNullException.ThrowIfNull(mongoService);
        _database = mongoService.Database;
    }

    public ITaskRepository CreateTaskRepository()
    {
        return new MongoTaskRepository(_database);
    }
}
