namespace bb.db;

public interface IDatabaseFactory
{
    ITaskRepository CreateTaskRepository();
}
