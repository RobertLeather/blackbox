using MongoDB.Driver;
using DomainTask = global::Task;

namespace bb.db;

public sealed class MongoTaskRepository : ITaskRepository
{
    private readonly IMongoCollection<DomainTask> _tasks;

    public MongoTaskRepository(IMongoDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        MongoConfigurator.EnsureConfigured();
        _tasks = database.GetCollection<DomainTask>(MongoService.TaskCollectionName);
    }

    public async System.Threading.Tasks.Task<DomainTask> CreateAsync(
        DomainTask task,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        await _tasks.InsertOneAsync(task, cancellationToken: cancellationToken);
        return task;
    }

    public async System.Threading.Tasks.Task<DomainTask?> GetByIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _tasks.Find(ById(taskId)).FirstOrDefaultAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<IReadOnlyList<DomainTask>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _tasks.Find(FilterDefinition<DomainTask>.Empty).ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<bool> UpdateAsync(
        DomainTask task,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        var result = await _tasks.ReplaceOneAsync(ById(task.TaskId), task, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async System.Threading.Tasks.Task<bool> DeleteAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var result = await _tasks.DeleteOneAsync(ById(taskId), cancellationToken);
        return result.DeletedCount > 0;
    }

    private static FilterDefinition<DomainTask> ById(Guid taskId)
    {
        return Builders<DomainTask>.Filter.Eq(task => task.TaskId, taskId);
    }
}
