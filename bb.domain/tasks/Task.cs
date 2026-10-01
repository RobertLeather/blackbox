namespace bb.domain;

// Define the Task record
// The Task is the blueprint for a Job, containing the necessary information to create and execute a Job.
// This is a definition of what can be run. 
public record Task
{
    public required Guid TaskId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public List<TaskStep> Steps { get; set; } = new List<TaskStep>();
}
