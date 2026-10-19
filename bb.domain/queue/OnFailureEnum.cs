namespace bb.domain;

using System.ComponentModel;

public enum OnFailureEnum
{
    [Description("Stop execution of the job")]
    Stop,
    [Description("Skip the current step")]
    SkipStep,
    [Description("Requeue the step with a limit")]
    LimitedRequeue,
    [Description("Requeue the step until manually stopped")]
    UnlimitedRequeueUntilManualStop
}