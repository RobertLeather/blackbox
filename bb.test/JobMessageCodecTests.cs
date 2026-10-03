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
        Assert.IsTrue(encoded.Encrypted);
        Assert.IsFalse(Encoding.UTF8.GetString(encoded.Body).Contains("small", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Encode_uses_level_1_for_2k_to_10k_payload()
    {
        var job = CreateJobWithJsonSizeAtLeast(JobMessageCodec.ThresholdLevel1);

        var encoded = _codec.Encode(job);

        Assert.AreEqual(JobMessageCodec.ContentEncodingZstd, encoded.ContentEncoding);
        Assert.AreEqual(1, encoded.ZstdLevel);
        Assert.IsTrue(encoded.Encrypted);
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
    public void Encode_Decode_round_trips_encrypted_job()
    {
        var job = CreateJob("encrypt-round-trip");
        var encoded = _codec.Encode(job);

        Assert.IsTrue(encoded.Encrypted);

        var decoded = _codec.Decode(
            encoded.Body,
            encoded.ContentEncoding,
            encoded.ZstdLevel,
            encrypted: true);

        AssertJobsEqual(job, decoded);
    }

    [TestMethod]
    public void Encode_Decode_round_trips_job_result_and_error()
    {
        var result = new JobResult
        {
            Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            JobId = Guid.Parse("11111111-2222-3333-4444-555555555555"),
            CompletedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            Status = JobStatus.Succeeded,
            Steps =
            [
                new JobStepResult
                {
                    JobStepId = Guid.Parse("99999999-8888-7777-6666-555555555555"),
                    StepNumber = 1,
                    ExitCode = 0,
                    Stdout = "ok",
                    Stderr = string.Empty,
                    StartedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                    CompletedAt = new DateTime(2026, 1, 2, 0, 0, 1, DateTimeKind.Utc),
                },
            ],
        };

        var encodedResult = _codec.EncodeResult(result);
        var decodedResult = _codec.DecodeResult(
            encodedResult.Body,
            encodedResult.ContentEncoding,
            encodedResult.ZstdLevel,
            encodedResult.Encrypted);

        Assert.AreEqual(result.Id, decodedResult.Id);
        Assert.AreEqual(result.JobId, decodedResult.JobId);
        Assert.AreEqual(result.Status, decodedResult.Status);
        Assert.HasCount(1, decodedResult.Steps);

        var error = new JobError
        {
            Id = Guid.NewGuid(),
            JobId = result.JobId,
            FailedAt = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
            Message = "boom",
            StackTrace = "stack",
            StepNumber = 1,
        };

        var encodedError = _codec.EncodeError(error);
        var decodedError = _codec.DecodeError(
            encodedError.Body,
            encodedError.ContentEncoding,
            encodedError.ZstdLevel,
            encodedError.Encrypted);

        Assert.AreEqual(error.Id, decodedError.Id);
        Assert.AreEqual(error.Message, decodedError.Message);
        Assert.AreEqual(error.StepNumber, decodedError.StepNumber);
    }

    [TestMethod]
    public void Decode_accepts_plaintext_when_encrypted_flag_is_false()
    {
        var job = CreateJob("legacy-plaintext");
        var json = JsonSerializer.SerializeToUtf8Bytes(job);

        var decoded = _codec.Decode(json, contentEncoding: null, zstdLevel: null, encrypted: false);

        AssertJobsEqual(job, decoded);
    }

    private static void AssertJobsEqual(Job expected, Job actual)
    {
        Assert.AreEqual(expected.Id, actual.Id);
        Assert.AreEqual(expected.Name, actual.Name);
        Assert.AreEqual(expected.CreatedAt, actual.CreatedAt);
        Assert.AreEqual(expected.TaskId, actual.TaskId);
        Assert.AreEqual(expected.UserId, actual.UserId);
        Assert.AreEqual(expected.Status, actual.Status);
        CollectionAssert.AreEqual(expected.Steps, actual.Steps);
    }

    private static Job CreateJob(string name) => new()
    {
        Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
        Name = name,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        TaskId = Guid.Parse("11111111-2222-3333-4444-555555555555"),
        UserId = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"),
        Status = JobStatus.Queued,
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
