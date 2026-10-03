using MongoDB.Driver;
using bb.db.Interfaces;
using bb.domain;

namespace bb.db;

// Persists TaskStep blueprints in tasksteptable; IMongoDbBase ids map to TaskStepId.
public class TaskStepTable : IMongoDbBase<bb.domain.TaskStep>
{
    private readonly IMongoCollection<bb.domain.TaskStep> _taskSteps;

    public TaskStepTable(MongoService mongoService)
    {
        _taskSteps = mongoService.GetCollection<bb.domain.TaskStep>("tasksteptable");
    }

    internal TaskStepTable(IMongoCollection<bb.domain.TaskStep> taskSteps)
    {
        _taskSteps = taskSteps;
    }

    public void Create(TaskStep item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.TaskStepId == Guid.Empty)
        {
            item.TaskStepId = Guid.NewGuid();
        }

        _taskSteps.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _taskSteps.DeleteOne(taskStep => taskStep.TaskStepId == id);
    }

    public IReadOnlyList<bb.domain.TaskStep> GetAll()
    {
        return _taskSteps.Find(Builders<bb.domain.TaskStep>.Filter.Empty).ToList();
    }

    public bb.domain.TaskStep? GetById(Guid taskStepId)
    {
        return _taskSteps.Find(taskStep => taskStep.TaskStepId == taskStepId).FirstOrDefault();
    }

    public void Update(Guid id, TaskStep item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.TaskStepId = id;
        _taskSteps.ReplaceOne(taskStep => taskStep.TaskStepId == id, item);
    }
}
