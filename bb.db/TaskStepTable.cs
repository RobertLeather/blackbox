using MongoDB.Driver;
using bb.db.Interfaces;
using bb.domain;

namespace bb.db;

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
        throw new NotImplementedException();
    }

    public void Delete(Guid id)
    {
        throw new NotImplementedException();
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
        throw new NotImplementedException();
    }

    TaskStep IMongoDbBase<TaskStep>.GetAll()
    {
        throw new NotImplementedException();
    }
}