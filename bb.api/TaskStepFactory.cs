namespace bb.api;

public class TaskStepFactory
{
    private readonly bb.db.TaskStepTable _taskStepFactory;
    private readonly bb.db.TaskTable _taskTable;

    public TaskStepFactory(bb.db.TaskStepTable taskStepFactory, bb.db.TaskTable taskTable)
    {
        _taskStepFactory = taskStepFactory;
        _taskTable = taskTable;
    }

    public IReadOnlyList<bb.domain.TaskStep> GetAll()
    {
        return _taskStepFactory.GetAll();
    }

    public bb.domain.TaskStep? GetById(Guid taskStepId)
    {
        return _taskStepFactory.GetById(taskStepId);
    }

    public bb.domain.TaskStep Create(bb.domain.TaskStep taskStep)
    {
        ArgumentNullException.ThrowIfNull(taskStep);
        Validate(taskStep);

        if (_taskTable.GetById(taskStep.TaskId) is null)
        {
            throw new InvalidOperationException($"Task '{taskStep.TaskId}' was not found.");
        }

        _taskStepFactory.Create(taskStep);
        return taskStep;
    }

    public bb.domain.TaskStep? Update(Guid taskStepId, bb.domain.TaskStep taskStep)
    {
        ArgumentNullException.ThrowIfNull(taskStep);
        if (_taskStepFactory.GetById(taskStepId) is null)
        {
            return null;
        }

        Validate(taskStep);

        if (_taskTable.GetById(taskStep.TaskId) is null)
        {
            throw new InvalidOperationException($"Task '{taskStep.TaskId}' was not found.");
        }

        _taskStepFactory.Update(taskStepId, taskStep);
        return taskStep;
    }

    public bool Delete(Guid taskStepId)
    {
        if (_taskStepFactory.GetById(taskStepId) is null)
        {
            return false;
        }

        _taskStepFactory.Delete(taskStepId);
        return true;
    }

    private static void Validate(bb.domain.TaskStep taskStep)
    {
        if (taskStep.TaskId == Guid.Empty)
        {
            throw new InvalidOperationException("TaskStep TaskId is required.");
        }

        if (string.IsNullOrWhiteSpace(taskStep.Title))
        {
            throw new InvalidOperationException("TaskStep title is required.");
        }

        if (!Enum.IsDefined(taskStep.OnFailureAction))
        {
            throw new InvalidOperationException("TaskStep OnFailureAction is invalid.");
        }

        if (taskStep.RequeueCount < 0)
        {
            throw new InvalidOperationException("TaskStep RequeueCount cannot be negative.");
        }

        if (taskStep.OnFailureAction == bb.domain.OnFailureEnum.LimitedRequeue && taskStep.RequeueCount <= 0)
        {
            throw new InvalidOperationException(
                "TaskStep RequeueCount must be greater than zero when OnFailureAction is LimitedRequeue.");
        }
    }
}
