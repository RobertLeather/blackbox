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

    public bb.domain.Task? GetByIdAndVersion(Guid taskId, string version)
        => _taskFactory.GetByIdAndVersion(taskId, version);

    public IReadOnlyList<bb.domain.Task> GetByVersion(string version)
        => _taskFactory.GetByVersion(version);

    public bb.domain.Task Create(bb.domain.Task task)
    {
        ArgumentNullException.ThrowIfNull(task);
        if (string.IsNullOrWhiteSpace(task.Title))
        {
            throw new InvalidOperationException("Task title is required.");
        }

        if (string.IsNullOrWhiteSpace(task.Version))
        {
            task.Version = bb.db.TaskTable.DefaultVersion;
        }

        _taskFactory.Create(task);
        return task;
    }

    public bb.domain.Task? Update(Guid taskId, bb.domain.Task task)
    {
        ArgumentNullException.ThrowIfNull(task);
        if (_taskFactory.GetById(taskId) is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(task.Title))
        {
            throw new InvalidOperationException("Task title is required.");
        }

        if (string.IsNullOrWhiteSpace(task.Version))
        {
            task.Version = bb.db.TaskTable.DefaultVersion;
        }

        _taskFactory.Update(taskId, task);
        return task;
    }

    public bool Delete(Guid taskId)
    {
        if (_taskFactory.GetById(taskId) is null)
        {
            return false;
        }

        _taskFactory.Delete(taskId);
        return true;
    }
}
