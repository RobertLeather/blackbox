using RabbitMQ.Client;

namespace bb.queue;

internal static class QueueMessageHeaders
{
    public static void Apply(
        IBasicProperties properties,
        JobMessageCodec.EncodedJobMessage encoded)
    {
        properties.Persistent = true;
        properties.ContentType = encoded.ContentType;
        properties.ContentEncoding = encoded.ContentEncoding;
        properties.Headers = new Dictionary<string, object>
        {
            [JobMessageCodec.HeaderEncrypted] = encoded.Encrypted,
        };

        if (encoded.ZstdLevel is int level)
        {
            properties.Headers[JobMessageCodec.HeaderZstdLevel] = level;
        }
    }

    public static (string? ContentEncoding, int? ZstdLevel, bool Encrypted) Read(IBasicProperties? properties)
    {
        var contentEncoding = properties?.ContentEncoding;
        var headers = properties?.Headers;

        int? zstdLevel = null;
        if (headers is not null &&
            headers.TryGetValue(JobMessageCodec.HeaderZstdLevel, out var levelValue) &&
            levelValue is not null)
        {
            zstdLevel = Convert.ToInt32(levelValue);
        }

        var encrypted = false;
        if (headers is not null &&
            headers.TryGetValue(JobMessageCodec.HeaderEncrypted, out var encryptedValue) &&
            encryptedValue is not null)
        {
            encrypted = encryptedValue switch
            {
                bool flag => flag,
                byte[] bytes when bytes.Length == 1 => bytes[0] != 0,
                _ => Convert.ToBoolean(encryptedValue),
            };
        }

        return (contentEncoding, zstdLevel, encrypted);
    }
}
