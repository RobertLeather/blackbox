namespace bb.domain;

// Define the Task record
// The Task is the blueprint for a Job, containing the necessary information to create and execute a Job.
// This is a definition of what can be run.
// Version is a semver string used for catalog download integrity (local working copy vs remote feed).
public record Task
{
    public required Guid TaskId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    /// <summary>
    /// Semver catalog version for this blueprint (e.g. "1.0.0").
    /// Used to decide whether a remote download is newer than the local copy.
    /// </summary>
    public string Version { get; set; } = "1.0.0";
    public List<TaskStep> Steps { get; set; } = new List<TaskStep>();
}
