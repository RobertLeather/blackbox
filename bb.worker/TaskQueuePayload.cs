using System.Text.Json;

public static class TaskQueuePayload
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static global::Task Deserialize(string json)
    {
        return JsonSerializer.Deserialize<global::Task>(json, JsonOptions)
            ?? throw new InvalidOperationException("Task payload was empty.");
    }
}
