namespace bb.agent;

public interface ICommandExecutor
{
    CommandExecutionResult Execute(string command, IReadOnlyDictionary<string, string> environmentVariables);
}

public sealed class CommandExecutionResult
{
    public required int ExitCode { get; init; }
    public required string Stdout { get; init; }
    public required string Stderr { get; init; }
}
