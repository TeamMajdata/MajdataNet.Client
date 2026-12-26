using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks the public replay endpoint with synthetic responses in both supported layouts.</summary>
    public sealed class ReplayTests
    {
        /// <summary>The individual play used by the replay fixtures.</summary>
        private const string PlayId = "abcdefabcdefabcdefabcdef";

        /// <summary>One valid millisecond event, including zero values.</summary>
        private const string Input = """{"version":0,"inputId":0,"state":0,"timestampMs":0}""";

        /// <summary>Reads current events in submission order through the configured API prefix.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReadsMillisecondsByIndividualScoreId()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.OK, """
                {"play_record_id":"abcdefabcdefabcdefabcdef","records":[
                  {"version":127,"inputId":127,"state":1,"timestampMs":2147483647},
                  {"version":0,"inputId":128,"state":0,"timestampMs":-2147483648}]}
                """);
            response.Headers.Add("X-Record-Size", "6");

            var result = await session.Client.Scores.GetRecordAsync(PlayId.ToUpperInvariant());

            Assert.False(JsonSerializer.IsReflectionEnabledByDefault);
            Assert.True(result.TryGetValue(out var replay));
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            Assert.Equal(PlayId, replay.PlayRecordId);
            Assert.Equal(6, replay.RecordSize);
            Assert.Equal(2, replay.Records.Length);
            Assert.Equal(127, replay.Records[0].Version);
            Assert.Equal(127, replay.Records[0].InputId);
            Assert.Equal(1, replay.Records[0].State);
            Assert.Equal(int.MaxValue, replay.Records[0].TimestampMs);
            Assert.Null(replay.Records[0].TimestampTicks);
            Assert.Equal(128, replay.Records[1].InputId);
            Assert.Equal(int.MinValue, replay.Records[1].TimestampMs);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/ABCDEFABCDEFABCDEFABCDEF/record");
            Assert.Null(request.Body);
            Assert.Empty(session.Background.Requests);
            Assert.Empty(session.Downloads.Requests);
        }

        /// <summary>Follows a recorded modification to a play and uses its sole ID for the replay.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ModificationAndPlayIdentifyTheSameReplay()
        {
            using var session = new TestSession();
            const string BestId = "123456789012345678901234";
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"123456789012345678901234","modifications":[
                    {"play_record_id":"abcdefabcdefabcdefabcdef","type":31,"hasRecord":true}]}
                """);
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"abcdefabcdefabcdefabcdef","hasRecord":true}""");
            session.Api.Enqueue(HttpStatusCode.OK, $$"""{"play_record_id":"{{PlayId}}","records":[{{Input}}]}""");

            var scores = session.Client.Scores;
            var best = await scores.GetDetailsAsync(BestId);
            var change = Assert.Single(best.Value!.Modifications!);
            Assert.True(change.HasRecord);
            var play = await scores.GetDetailsAsync(change.PlayRecordId);
            Assert.True(play.Value!.HasRecord);
            Assert.Equal(PlayId, play.Value.Id);
            var replay = await scores.GetRecordAsync(play.Value.Id);

            Assert.Equal(PlayId, replay.Value!.PlayRecordId);
            var requests = session.Api.Requests;
            Assert.Equal(3, requests.Length);
            Assert.Equal("/api3/api/maiscore/by-id/" + BestId, requests[0].Uri.PathAndQuery);
            Assert.Equal("/api3/api/maiscore/by-id/" + PlayId, requests[1].Uri.PathAndQuery);
            Assert.Equal("/api3/api/maiscore/" + PlayId + "/record", requests[2].Uri.PathAndQuery);
        }

        /// <summary>Reads all eight bits of legacy input fields and the complete signed tick count.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PreservesLegacyTimestampsAndWideStates()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.OK, """
                {"play_record_id":"abcdefabcdefabcdefabcdef","records":[
                  {"version":255,"inputId":0,"state":128,"timestampTicks":-9223372036854775808},
                  {"version":128,"inputId":255,"state":255,"timestampTicks":9223372036854775807}]}
                """);
            response.Headers.Add("X-Record-Size", "11");

            var result = await session.Client.Scores.GetRecordAsync(PlayId);

            Assert.True(result.TryGetValue(out var replay));
            Assert.Equal(11, replay.RecordSize);
            Assert.Equal(255, replay.Records[0].Version);
            Assert.Equal(128, replay.Records[0].State);
            Assert.Equal(long.MinValue, replay.Records[0].TimestampTicks);
            Assert.Null(replay.Records[0].TimestampMs);
            Assert.Equal(255, replay.Records[1].InputId);
            Assert.Equal(255, replay.Records[1].State);
            Assert.Equal(long.MaxValue, replay.Records[1].TimestampTicks);
            session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/" + PlayId + "/record");
        }

        /// <summary>Handles a proxy that removed the storage metadata header.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReadsZeroTimestampWithoutTheOptionalHeader()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, $$"""{"play_record_id":"{{PlayId}}","records":[{{Input}}]}""");

            var result = await session.Client.Scores.GetRecordAsync(PlayId);

            Assert.True(result.TryGetValue(out var replay));
            Assert.Equal(6, replay.RecordSize);
            Assert.Equal(0, Assert.Single(replay.Records).TimestampMs);
        }

        /// <summary>Rejects malformed successes without retrying a read or returning a partial recording.</summary>
        /// <param name="records">The events as JSON.</param>
        /// <param name="header">The optional event size header.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("null", null)]
        [InlineData("[]", null)]
        [InlineData("[null]", "6")]
        [InlineData("""[{"inputId":1,"state":1,"timestampMs":0}]""", "6")]
        [InlineData("""[{"version":1,"inputId":1,"state":1}]""", "6")]
        [InlineData("""[{"version":1,"inputId":1,"state":1,"timestampMs":0,"timestampTicks":0}]""", "6")]
        [InlineData("""[{"version":128,"inputId":1,"state":1,"timestampMs":1}]""", "6")]
        [InlineData("""[{"version":1,"inputId":1,"state":2,"timestampMs":1}]""", "6")]
        [InlineData("""[{"version":1,"inputId":1,"state":1,"timestampMs":2147483648}]""", "6")]
        [InlineData("[" + Input + """,{"version":1,"inputId":1,"state":1,"timestampTicks":1234}]""", null)]
        [InlineData("[" + Input + "]", "11")]
        [InlineData("[" + Input + "]", "unknown")]
        public async Task RejectsInvalidRecords(string records, string? header)
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.OK, $$"""{"play_record_id":"{{PlayId}}","records":{{records}}}""");
            if (header is not null)
            {
                response.Headers.Add("X-Record-Size", header);
            }

            var result = await session.Client.Scores.GetRecordAsync(PlayId);

            Assert.Null(result.Value);
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.False(result.Error.OutcomeUnknown);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Verifies the success status, required fields and identity of the returned play.</summary>
        /// <param name="status">The HTTP status code.</param>
        /// <param name="body">The simulated service response.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(204, "")]
        [InlineData(200, "{}")]
        [InlineData(200, """{"play_record_id":"abcdefabcdefabcdefabcdef"}""")]
        [InlineData(200, """{"records":[""" + Input + "]}")]
        [InlineData(200, """{"play_record_id":"123456789012345678901234","records":[""" + Input + "]}")]
        public async Task RejectsUnexpectedSuccess(int status, string body)
        {
            using var session = new TestSession();
            session.Api.Enqueue((HttpStatusCode)status, body);

            var result = await session.Client.Scores.GetRecordAsync(PlayId);

            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.False(result.Error.OutcomeUnknown);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Preserves service failures without choosing a different play.</summary>
        /// <param name="status">The HTTP status code.</param>
        /// <param name="code">The wire business code.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(404, ApiReturnCode.NoSuchItem)]
        [InlineData(500, ApiReturnCode.Error)]
        public async Task PreservesReplayFailures(int status, ApiReturnCode code)
        {
            using var session = new TestSession();
            session.Api.Enqueue((HttpStatusCode)status, $$"""{"code":{{(int)code}},"message":"Replay unavailable"}""");

            var result = await session.Client.Scores.GetRecordAsync(PlayId);

            Assert.Equal((HttpStatusCode)status, result.StatusCode);
            Assert.Equal(ApiErrorKind.Http, result.Error!.Kind);
            Assert.Equal(code, result.Error.Code);
            Assert.False(result.Error.OutcomeUnknown);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Validates the identifier and propagates caller cancellation before any network request.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidOrCanceledReplayDoesNotSend()
        {
            using var session = new TestSession();
            var scores = session.Client.Scores;
            await Assert.ThrowsAsync<ArgumentException>(() => scores.GetRecordAsync("short"));
            await Assert.ThrowsAsync<ArgumentException>(() => scores.GetRecordAsync("0123456789abcdef0123456g"));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scores.GetRecordAsync(PlayId, new CancellationToken(true)));
            Assert.Empty(session.Api.Requests);
        }
    }
}
