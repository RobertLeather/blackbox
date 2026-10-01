using bb.domain;

namespace bb.agent;

public class JobProcessor
{
    public void ProcessJob(Job job)
    {
        Console.WriteLine(
            $"Processing job {job.Id} ({job.Name}) for task {job.TaskId} with {job.Steps.Count} step(s).");
    }
}
