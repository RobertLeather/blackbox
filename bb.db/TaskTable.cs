using MongoDB.Driver;
using bb.db.Interfaces;

namespace bb.db;

public class TaskTable : IMongoDbBase<bb.domain.Task>
{
    public const string DefaultVersion = "1.0.0";

    private readonly IMongoCollection<bb.domain.Task> _tasks;

    public TaskTable(MongoService mongoService)
    {
        _tasks = mongoService.GetCollection<bb.domain.Task>("tasktable");
    }

    internal TaskTable(IMongoCollection<bb.domain.Task> tasks)
    {
        _tasks = tasks;
    }

    public void Create(domain.Task item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.TaskId == Guid.Empty)
        {
            item.TaskId = Guid.NewGuid();
        }

        NormalizeVersion(item);
        _tasks.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _tasks.DeleteOne(task => task.TaskId == id);
    }

    public IReadOnlyList<bb.domain.Task> GetAll()
    {
        var tasks = _tasks.Find(Builders<bb.domain.Task>.Filter.Empty).ToList();
        foreach (var task in tasks)
        {
            NormalizeVersion(task);
        }

        return tasks;
    }

    public bb.domain.Task? GetById(Guid taskId)
    {
        var task = _tasks.Find(task => task.TaskId == taskId).FirstOrDefault();
        if (task is not null)
        {
            NormalizeVersion(task);
        }

        return task;
    }

    /// <summary>
    /// Looks up a task by id and exact catalog version (download integrity checks).
    /// Treats missing/blank stored Version as <see cref="DefaultVersion"/>.
    /// </summary>
    public bb.domain.Task? GetByIdAndVersion(Guid taskId, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        var normalized = version.Trim();
        var task = GetById(taskId);
        if (task is null)
        {
            return null;
        }

        return string.Equals(task.Version, normalized, StringComparison.Ordinal) ? task : null;
    }

    /// <summary>
    /// Returns all local tasks that match the given catalog version.
    /// Treats missing/blank stored Version as <see cref="DefaultVersion"/>.
    /// </summary>
    public IReadOnlyList<bb.domain.Task> GetByVersion(string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        var normalized = version.Trim();
        return GetAll()
            .Where(task => string.Equals(task.Version, normalized, StringComparison.Ordinal))
            .ToList();
    }

    public void Update(Guid id, domain.Task item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.TaskId = id;
        NormalizeVersion(item);
        _tasks.ReplaceOne(task => task.TaskId == id, item);
    }

    private static void NormalizeVersion(bb.domain.Task item)
    {
        if (string.IsNullOrWhiteSpace(item.Version))
        {
            item.Version = DefaultVersion;
        }
        else
        {
            item.Version = item.Version.Trim();
        }
    }
}
