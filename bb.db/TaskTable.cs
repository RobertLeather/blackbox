using MongoDB.Driver;
using bb.db.Interfaces;

namespace bb.db;

public class TaskTable : IMongoDbBase<bb.domain.Task>
{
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

        _tasks.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _tasks.DeleteOne(task => task.TaskId == id);
    }

    public IReadOnlyList<bb.domain.Task> GetAll()
    {
        return _tasks.Find(Builders<bb.domain.Task>.Filter.Empty).ToList();
    }

    public bb.domain.Task? GetById(Guid taskId)
    {
        return _tasks.Find(task => task.TaskId == taskId).FirstOrDefault();
    }

    public void Update(Guid id, domain.Task item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.TaskId = id;
        _tasks.ReplaceOne(task => task.TaskId == id, item);
    }
}
