using Renci.SshNet;

namespace bb.agent;

public sealed class SshCommandExecutor : ICommandExecutor, IDisposable
{
    private readonly SshClient _client;

    public SshCommandExecutor(string host, int port, string username, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);

        _client = new SshClient(host, port, username, password);
        _client.Connect();
    }

    public CommandExecutionResult Execute(string command, IReadOnlyDictionary<string, string> environmentVariables)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);

        var fullCommand = BuildCommand(command, environmentVariables);
        using var sshCommand = _client.CreateCommand(fullCommand);
        var stdout = sshCommand.Execute() ?? string.Empty;

        return new CommandExecutionResult
        {
            ExitCode = sshCommand.ExitStatus ?? -1,
            Stdout = stdout,
            Stderr = sshCommand.Error ?? string.Empty,
        };
    }

    public void Dispose()
    {
        if (_client.IsConnected)
        {
            _client.Disconnect();
        }

        _client.Dispose();
    }

    internal static string BuildCommand(string command, IReadOnlyDictionary<string, string> environmentVariables)
    {
        if (environmentVariables.Count == 0)
        {
            return command;
        }

        var exports = environmentVariables.Select(pair =>
            $"export {ShellEscape(pair.Key)}={ShellEscape(pair.Value)}");
        return string.Join("; ", exports) + "; " + command;
    }

    private static string ShellEscape(string value) =>
        "'" + value.Replace("'", "'\"'\"'", StringComparison.Ordinal) + "'";
}
