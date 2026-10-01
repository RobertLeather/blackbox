using System.Text;
using System.Text.Json;
using bb.domain;
using bb.queue;

namespace bb.test;

[TestClass]
public sealed class JobMessageCodecTests
{
    private readonly JobMessageCodec _codec = new();

    [TestMethod]
    [DataRow(0, null)]
    [DataRow(2047, null)]
    [DataRow(2048, 1)]
    [DataRow(10239, 1)]
    [DataRow(10240, 2)]
    [DataRow(30719, 2)]
    [DataRow(30720, 3)]
    [DataRow(204799, 3)]
    [DataRow(204800, 6)]
    [DataRow(500000, 6)]
    public void SelectCompressionLevel_matches_size_bands(int size, int? expectedLevel)
    {
        Assert.AreEqual(expectedLevel, JobMessageCodec.SelectCompressionLevel(size));
    }

    [TestMethod]
    public void Encode_skips_compression_for_small_json()
    {
        var job = CreateJob("small");

        var encoded = _codec.Encode(job);

        Assert.IsNull(encoded.ContentEncoding);
        Assert.IsNull(encoded.ZstdLevel);
        Assert.AreEqual(JobMessageCodec.ContentTypeJson, encoded.ContentType);
        Assert.IsFalse(encoded.Encrypted);
        Assert.IsTrue(Encoding.UTF8.GetString(encoded.Body).Contains("small", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Encode_uses_level_1_for_2k_to_10k_payload()
    {
        var job = CreateJobWithJsonSizeAtLeast(JobMessageCodec.ThresholdLevel1);

        var encoded = _codec.Encode(job);

        Assert.AreEqual(JobMessageCodec.ContentEncodingZstd, encoded.ContentEncoding);
        Assert.AreEqual(1, encoded.ZstdLevel);
        Assert.IsFalse(encoded.Encrypted);
    }

    [TestMethod]
    public void Encode_uses_level_2_for_10k_to_30k_payload()
    {
        var job = CreateJobWithJsonSizeAtLeast(JobMessageCodec.ThresholdLevel2);

        var encoded = _codec.Encode(job);

        Assert.AreEqual(2, encoded.ZstdLevel);
        Assert.AreEqual(JobMessageCodec.ContentEncodingZstd, encoded.ContentEncoding);
    }

    [TestMethod]
    public void Encode_uses_level_3_for_30k_to_200k_payload()
    {
        var job = CreateJobWithJsonSizeAtLeast(JobMessageCodec.ThresholdLevel3);

        var encoded = _codec.Encode(job);

        Assert.AreEqual(3, encoded.ZstdLevel);
    }

    [TestMethod]
    public void Encode_uses_level_6_for_payloads_at_least_200k()
    {
        var job = CreateJobWithJsonSizeAtLeast(JobMessageCodec.ThresholdLevel6);

        var encoded = _codec.Encode(job);

        Assert.AreEqual(6, encoded.ZstdLevel);
    }

    [TestMethod]
    public void Encode_Decode_round_trips_uncompressed_job()
    {
        var job = CreateJob("round-trip-small");

        var encoded = _codec.Encode(job);
        var decoded = _codec.Decode(
            encoded.Body,
            encoded.ContentEncoding,
            encoded.ZstdLevel,
            encoded.Encrypted);

        AssertJobsEqual(job, decoded);
    }

    [TestMethod]
    public void Encode_Decode_round_trips_compressed_job()
    {
        var job = CreateJobWithJsonSizeAtLeast(JobMessageCodec.ThresholdLevel1);

        var encoded = _codec.Encode(job);
        Assert.IsNotNull(encoded.ZstdLevel);

        var decoded = _codec.Decode(
            encoded.Body,
            encoded.ContentEncoding,
            encoded.ZstdLevel,
            encoded.Encrypted);

        AssertJobsEqual(job, decoded);
    }

    [TestMethod]
    public void Decode_treats_encryption_flag_as_identity_stub()
    {
        var job = CreateJob("encrypt-stub");
        var encoded = _codec.Encode(job);

        var decoded = _codec.Decode(
            encoded.Body,
            encoded.ContentEncoding,
            encoded.ZstdLevel,
            encrypted: true);

        AssertJobsEqual(job, decoded);
    }

    private static void AssertJobsEqual(Job expected, Job actual)
    {
        Assert.AreEqual(expected.Id, actual.Id);
        Assert.AreEqual(expected.Name, actual.Name);
        Assert.AreEqual(expected.CreatedAt, actual.CreatedAt);
        Assert.AreEqual(expected.TaskId, actual.TaskId);
        Assert.AreEqual(expected.UserId, actual.UserId);
        CollectionAssert.AreEqual(expected.Steps, actual.Steps);
    }

    private static Job CreateJob(string name) => new()
    {
        Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
        Name = name,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        TaskId = Guid.Parse("11111111-2222-3333-4444-555555555555"),
        UserId = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"),
        Steps = [],
    };

    private static Job CreateJobWithJsonSizeAtLeast(int minimumUtf8Bytes)
    {
        var padding = minimumUtf8Bytes;
        Job job;
        do
        {
            job = CreateJob(new string('x', padding));
            var size = JsonSerializer.SerializeToUtf8Bytes(job).Length;
            if (size >= minimumUtf8Bytes)
            {
                return job;
            }

            padding += minimumUtf8Bytes - size + 16;
        }
        while (true);
    }
}
