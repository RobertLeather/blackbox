namespace bb.api;

public class TaskFactory
{
    public IReadOnlyList<bb.domain.Task> GetAll()
    {
        // Database access will be added later.
        return [];
    }

    public bb.domain.Task? GetById(Guid taskId)
    {
        // Database access will be added later.
        return null;
    }
}
