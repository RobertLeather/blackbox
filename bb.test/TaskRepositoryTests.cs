using System.Net.Sockets;
using bb.db;
using DomainTask = global::Task;

namespace bb.test;

[TestClass]
public sealed class TaskRepositoryTests
{
    private static ITaskRepository CreateRepository()
    {
        IDatabaseFactory factory = new ConcreteDatabaseFactory();
        return factory.CreateTaskRepository();
    }

    [TestMethod]
    public void CreateTaskRepository_ReturnsMongoTaskRepository()
    {
        var repository = CreateRepository();

        Assert.IsInstanceOfType<MongoTaskRepository>(repository);
    }

    [TestMethod]
    public async System.Threading.Tasks.Task Create_GetById_Update_Delete_RoundTrip()
    {
        await EnsureMongoIsAvailable();

        var repository = CreateRepository();
        var taskId = Guid.NewGuid();
        var created = new DomainTask
        {
            TaskId = taskId,
            Title = "Factory CRUD task",
            Description = "Created by TaskRepositoryTests"
        };

        try
        {
            var inserted = await repository.CreateAsync(created);
            Assert.AreEqual(taskId, inserted.TaskId);

            var loaded = await repository.GetByIdAsync(taskId);
            Assert.IsNotNull(loaded);
            Assert.AreEqual("Factory CRUD task", loaded.Title);
            Assert.AreEqual("Created by TaskRepositoryTests", loaded.Description);

            loaded.Title = "Updated title";
            loaded.Description = "Updated description";
            var updated = await repository.UpdateAsync(loaded);
            Assert.IsTrue(updated);

            var reloaded = await repository.GetByIdAsync(taskId);
            Assert.IsNotNull(reloaded);
            Assert.AreEqual("Updated title", reloaded.Title);
            Assert.AreEqual("Updated description", reloaded.Description);

            var all = await repository.GetAllAsync();
            Assert.IsTrue(all.Any(task => task.TaskId == taskId));
        }
        finally
        {
            await repository.DeleteAsync(taskId);
        }

        Assert.IsNull(await repository.GetByIdAsync(taskId));
    }

    [TestMethod]
    public async System.Threading.Tasks.Task Update_ReturnsFalse_WhenTaskDoesNotExist()
    {
        await EnsureMongoIsAvailable();

        var repository = CreateRepository();
        var missing = new DomainTask
        {
            TaskId = Guid.NewGuid(),
            Title = "Missing"
        };

        Assert.IsFalse(await repository.UpdateAsync(missing));
    }

    [TestMethod]
    public async System.Threading.Tasks.Task Delete_ReturnsFalse_WhenTaskDoesNotExist()
    {
        await EnsureMongoIsAvailable();

        var repository = CreateRepository();

        Assert.IsFalse(await repository.DeleteAsync(Guid.NewGuid()));
    }

    [TestMethod]
    public async System.Threading.Tasks.Task GetById_ReturnsNull_WhenTaskDoesNotExist()
    {
        await EnsureMongoIsAvailable();

        var repository = CreateRepository();

        Assert.IsNull(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    private static async System.Threading.Tasks.Task EnsureMongoIsAvailable()
    {
        try
        {
            using var client = new TcpClient();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await client.ConnectAsync("localhost", 27017, timeout.Token);
        }
        catch (Exception ex) when (ex is SocketException or TimeoutException or OperationCanceledException)
        {
            Assert.Inconclusive("MongoDB is not running on localhost:27017.");
        }
    }
}
