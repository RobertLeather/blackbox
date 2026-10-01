using System.Text.Json;
using bb.domain;
using ZstdSharp;

namespace bb.queue;

internal sealed class JobMessageCodec
{
    public const string ContentTypeJson = "application/json";
    public const string ContentEncodingZstd = "zstd";
    public const string HeaderZstdLevel = "x-zstd-level";
    public const string HeaderEncrypted = "x-encrypted";

    // Thresholds are UTF-8 JSON byte lengths.
    // < 2048: none; [2048, 10240): 1; [10240, 30720): 2; [30720, 204800): 3; >= 204800: 6
    public const int ThresholdLevel1 = 2048;
    public const int ThresholdLevel2 = 10 * 1024;
    public const int ThresholdLevel3 = 30 * 1024;
    public const int ThresholdLevel6 = 200 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    internal readonly record struct EncodedJobMessage(
        byte[] Body,
        string ContentType,
        string? ContentEncoding,
        int? ZstdLevel,
        bool Encrypted);

    public EncodedJobMessage Encode(Job job)
    {
        ArgumentNullException.ThrowIfNull(job);

        var json = JsonSerializer.SerializeToUtf8Bytes(job, JsonOptions);
        var (compressed, level) = Compress(json);
        var body = Encrypt(compressed);

        return new EncodedJobMessage(
            Body: body,
            ContentType: ContentTypeJson,
            ContentEncoding: level is null ? null : ContentEncodingZstd,
            ZstdLevel: level,
            Encrypted: false);
    }

    public Job Decode(
        ReadOnlySpan<byte> body,
        string? contentEncoding,
        int? zstdLevel,
        bool encrypted)
    {
        var payload = Decrypt(body, encrypted);

        if (string.Equals(contentEncoding, ContentEncodingZstd, StringComparison.OrdinalIgnoreCase))
        {
            payload = Decompress(payload, zstdLevel);
        }

        var job = JsonSerializer.Deserialize<Job>(payload, JsonOptions);
        return job ?? throw new InvalidOperationException("Job message deserialized to null.");
    }

    internal static int? SelectCompressionLevel(int utf8ByteLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(utf8ByteLength);

        if (utf8ByteLength < ThresholdLevel1)
        {
            return null;
        }

        if (utf8ByteLength < ThresholdLevel2)
        {
            return 1;
        }

        if (utf8ByteLength < ThresholdLevel3)
        {
            return 2;
        }

        if (utf8ByteLength < ThresholdLevel6)
        {
            return 3;
        }

        return 6;
    }

    private static (byte[] Payload, int? Level) Compress(byte[] json)
    {
        var level = SelectCompressionLevel(json.Length);
        if (level is null)
        {
            return (json, null);
        }

        using var compressor = new Compressor(level.Value);
        return (compressor.Wrap(json).ToArray(), level);
    }

    private static byte[] Decompress(byte[] payload, int? zstdLevel)
    {
        using var decompressor = new Decompressor();
        return decompressor.Unwrap(payload).ToArray();
    }

    // Boilerplate: encryption algorithm TBD. Keep compress → encrypt order stable.
    private static byte[] Encrypt(byte[] payload) => payload;

    private static byte[] Decrypt(ReadOnlySpan<byte> payload, bool encrypted)
    {
        _ = encrypted;
        return payload.ToArray();
    }
}
