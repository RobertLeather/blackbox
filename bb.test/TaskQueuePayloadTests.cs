namespace bb.test;

[TestClass]
public sealed class TaskQueuePayloadTests
{
    [TestMethod]
    public void Deserialize_ReadsCamelCaseTaskJson()
    {
        const string json = """
            {"taskId":"5FCEEFF4-A1C1-4B8C-810F-2AFFC95BFC22","title":"Test task."}
            """;

        var task = TaskQueuePayload.Deserialize(json);

        Assert.AreEqual(Guid.Parse("5FCEEFF4-A1C1-4B8C-810F-2AFFC95BFC22"), task.TaskId);
        Assert.AreEqual("Test task.", task.Title);
    }

    [TestMethod]
    public void Deserialize_ThrowsWhenPayloadIsNull()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => TaskQueuePayload.Deserialize("null"));
    }
}
