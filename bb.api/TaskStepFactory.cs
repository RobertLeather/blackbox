namespace bb.api;

public class TaskStepFactory
{
    private readonly bb.db.TaskStepFactory _taskStepFactory;

    public TaskStepFactory(bb.db.TaskStepFactory taskStepFactory)
    {
        _taskStepFactory = taskStepFactory;
    }

    public IReadOnlyList<bb.domain.TaskStep> GetAll()
    {
        return _taskStepFactory.GetAll();
    }

    public bb.domain.TaskStep? GetById(Guid taskStepId)
    {
        return _taskStepFactory.GetById(taskStepId);
    }
}