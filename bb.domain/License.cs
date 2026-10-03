namespace bb.domain;

/// <summary>
/// Entitlement that unlocks a product or package for a user.
/// </summary>
public record License
{
    public required Guid Id { get; set; }
    public required string Key { get; set; }
    public required string ProductName { get; set; }
    public Guid? PackageId { get; set; }
    public Guid? AssignedUserId { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
