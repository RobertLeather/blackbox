namespace bb.api;

public class TaskFactory
{
    private readonly bb.db.TaskTable _taskFactory;

    public TaskFactory(bb.db.TaskTable taskFactory)
    {
        _taskFactory = taskFactory;
    }

    public IReadOnlyList<bb.domain.Task> GetAll()
    {
        return _taskFactory.GetAll();
    }

    public bb.domain.Task? GetById(Guid taskId)
    {
        return _taskFactory.GetById(taskId);
    }
}