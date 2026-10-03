using System.Security.Cryptography;
using System.Text.Json;
using bb.domain;
using ZstdSharp;

namespace bb.queue;

public sealed class JobMessageCodec
{
    public const string ContentTypeJson = "application/json";
    public const string ContentEncodingZstd = "zstd";
    public const string HeaderZstdLevel = "x-zstd-level";
    public const string HeaderEncrypted = "x-encrypted";

    /// <summary>
    /// Environment variable holding a base64-encoded 32-byte AES-256 key.
    /// When unset, <see cref="DevelopmentKey"/> is used (PoC only).
    /// </summary>
    public const string EncryptionKeyEnvironmentVariable = "BB_JOB_MESSAGE_KEY";

    // 32 zero-ish but non-trivial bytes, base64-encoded. PoC/dev default only.
    public const string DevelopmentKeyBase64 = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=";

    // Thresholds are UTF-8 JSON byte lengths.
    // < 2048: none; [2048, 10240): 1; [10240, 30720): 2; [30720, 204800): 3; >= 204800: 6
    public const int ThresholdLevel1 = 2048;
    public const int ThresholdLevel2 = 10 * 1024;
    public const int ThresholdLevel3 = 30 * 1024;
    public const int ThresholdLevel6 = 200 * 1024;

    private const int AesNonceSize = 12;
    private const int AesTagSize = 16;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly byte[] _key;

    public readonly record struct EncodedJobMessage(
        byte[] Body,
        string ContentType,
        string? ContentEncoding,
        int? ZstdLevel,
        bool Encrypted);

    public JobMessageCodec(byte[]? encryptionKey = null)
    {
        _key = encryptionKey ?? ResolveKey();
        if (_key.Length != 32)
        {
            throw new ArgumentException("AES-256 key must be exactly 32 bytes.", nameof(encryptionKey));
        }
    }

    public static byte[] DevelopmentKey { get; } = Convert.FromBase64String(DevelopmentKeyBase64);

    public EncodedJobMessage Encode(Job job) => EncodePayload(job);

    public EncodedJobMessage EncodeResult(JobResult result) => EncodePayload(result);

    public EncodedJobMessage EncodeError(JobError error) => EncodePayload(error);

    public Job Decode(
        ReadOnlySpan<byte> body,
        string? contentEncoding,
        int? zstdLevel,
        bool encrypted) => DecodePayload<Job>(body, contentEncoding, zstdLevel, encrypted);

    public JobResult DecodeResult(
        ReadOnlySpan<byte> body,
        string? contentEncoding,
        int? zstdLevel,
        bool encrypted) => DecodePayload<JobResult>(body, contentEncoding, zstdLevel, encrypted);

    public JobError DecodeError(
        ReadOnlySpan<byte> body,
        string? contentEncoding,
        int? zstdLevel,
        bool encrypted) => DecodePayload<JobError>(body, contentEncoding, zstdLevel, encrypted);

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

    private EncodedJobMessage EncodePayload<T>(T payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var json = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        var (compressed, level) = Compress(json);
        var body = Encrypt(compressed);

        return new EncodedJobMessage(
            Body: body,
            ContentType: ContentTypeJson,
            ContentEncoding: level is null ? null : ContentEncodingZstd,
            ZstdLevel: level,
            Encrypted: true);
    }

    private T DecodePayload<T>(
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

        var value = JsonSerializer.Deserialize<T>(payload, JsonOptions);
        return value ?? throw new InvalidOperationException($"{typeof(T).Name} message deserialized to null.");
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
        _ = zstdLevel;
        using var decompressor = new Decompressor();
        return decompressor.Unwrap(payload).ToArray();
    }

    // Layout: nonce (12) || ciphertext || tag (16). Order is compress → encrypt.
    private byte[] Encrypt(byte[] payload)
    {
        var nonce = new byte[AesNonceSize];
        RandomNumberGenerator.Fill(nonce);

        var ciphertext = new byte[payload.Length];
        var tag = new byte[AesTagSize];

        using var aes = new AesGcm(_key, AesTagSize);
        aes.Encrypt(nonce, payload, ciphertext, tag);

        var body = new byte[AesNonceSize + ciphertext.Length + AesTagSize];
        Buffer.BlockCopy(nonce, 0, body, 0, AesNonceSize);
        Buffer.BlockCopy(ciphertext, 0, body, AesNonceSize, ciphertext.Length);
        Buffer.BlockCopy(tag, 0, body, AesNonceSize + ciphertext.Length, AesTagSize);
        return body;
    }

    private byte[] Decrypt(ReadOnlySpan<byte> payload, bool encrypted)
    {
        if (!encrypted)
        {
            return payload.ToArray();
        }

        if (payload.Length < AesNonceSize + AesTagSize)
        {
            throw new CryptographicException("Encrypted payload is truncated.");
        }

        var nonce = payload[..AesNonceSize];
        var tag = payload[^AesTagSize..];
        var ciphertext = payload[AesNonceSize..^AesTagSize];
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(_key, AesTagSize);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);
        return plaintext;
    }

    private static byte[] ResolveKey()
    {
        var configured = Environment.GetEnvironmentVariable(EncryptionKeyEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configured))
        {
            return DevelopmentKey;
        }

        try
        {
            return Convert.FromBase64String(configured);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                $"{EncryptionKeyEnvironmentVariable} must be a base64-encoded 32-byte key.",
                ex);
        }
    }
}
