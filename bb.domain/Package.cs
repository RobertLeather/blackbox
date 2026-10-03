namespace bb.domain;

/// <summary>
/// Installable/runnable capability that agents can use when executing jobs.
/// </summary>
public record Package
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
    public string Version { get; set; } = "1.0.0";
    public string Description { get; set; } = "";
    public string InstallCommand { get; set; } = "";
    public string DefaultCommand { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
