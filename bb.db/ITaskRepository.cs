using DomainTask = global::Task;

namespace bb.db;

public interface ITaskRepository
{
    System.Threading.Tasks.Task<DomainTask> CreateAsync(DomainTask task, CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<DomainTask?> GetByIdAsync(Guid taskId, CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<IReadOnlyList<DomainTask>> GetAllAsync(CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<bool> UpdateAsync(DomainTask task, CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<bool> DeleteAsync(Guid taskId, CancellationToken cancellationToken = default);
}
