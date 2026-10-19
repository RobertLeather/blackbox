using bb.domain;

namespace bb.test;

[TestClass]
public sealed class EnumExtensionsTests
{
    [TestMethod]
    public void GetDescription_returns_description_attribute_for_on_failure_values()
    {
        Assert.AreEqual("Stop execution of the job", OnFailureEnum.Stop.GetDescription());
        Assert.AreEqual("Skip the current step", OnFailureEnum.SkipStep.GetDescription());
        Assert.AreEqual("Requeue the step with a limit", OnFailureEnum.LimitedRequeue.GetDescription());
        Assert.AreEqual("Requeue the step until manually stopped", OnFailureEnum.UnlimitedRequeueUntilManualStop.GetDescription());
    }
}
