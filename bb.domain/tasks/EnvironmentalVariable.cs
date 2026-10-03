namespace bb.domain;

public record EnvironmentVariable
{
    public required string Name { get; set; }
    public required string Value { get; set; }
}
