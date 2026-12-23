using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Exercises the read-only POST for catalog synchronization, including ordering and cancellation.</summary>
    public sealed class ChartBatchTests
    {
        /// <summary>Checks that no request is necessary for empty input and invalid limits are rejected.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EmptyAndInvalidInputsDoNotSend()
        {
            using var session = new TestSession();
            var charts = session.Client.Charts;
            var empty = await charts.GetInfosAsync([]);
            Assert.Empty(empty.Value!);
            Assert.Null(empty.StatusCode);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => charts.GetInfosAsync([], new ChartBatchOptions { BatchSize = 0 }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => charts.GetInfosAsync([], new ChartBatchOptions { MaxConcurrency = 0 }));
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Checks global deduplication, omitted identifiers and a successful empty second batch.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DefaultBatchesUseRealGuidsAndKeepEmptySuccess()
        {
            using var session = new TestSession();
            var ids = Enumerable.Range(0, 501).Select(_ => Guid.NewGuid()).ToArray();
            session.Api.Enqueue(HttpStatusCode.OK, $$$"""
                [{"metadata":{"id":"{{{ids[499]}}}"}},{"metadata":{"id":"{{{ids[0]}}}"}}]
                """);
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            var input = ids.Concat([ids[0], ids[500]]).ToArray();
            var result = await session.Client.Charts.GetInfosAsync(input);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            Assert.Equal(new[] { ids[0], ids[499] }, result.Value!.Select(info => info.Metadata.Id));
            var requests = session.Api.Requests;
            Assert.Equal(2, requests.Length);
            Assert.All(requests, request =>
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.Equal("/api3/api/maichart/info", request.Uri.PathAndQuery);
                Assert.Equal("application/json", request.MediaType);
            });
            using var first = JsonDocument.Parse(requests[0].Body!);
            using var second = JsonDocument.Parse(requests[1].Body!);
            Assert.Equal(ids[..500], first.RootElement.EnumerateArray().Select(value => value.GetGuid()));
            Assert.Equal(ids[500], Assert.Single(second.RootElement.EnumerateArray()).GetGuid());
        }

        /// <summary>Checks that two workers can overlap without publishing batches out of order.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OutOfOrderResponsesAreBoundedAndMergedInRequestOrder()
        {
            using var session = new TestSession();
            var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var firstTwo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var finishedOthers = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var started = 0;
            session.Api.Respond = async (request, token) =>
            {
                var id = Guid.Parse((await request.Content!.ReadAsStringAsync(token))[2..^2]);
                var index = Interlocked.Increment(ref started);
                if (index == 2)
                {
                    firstTwo.SetResult();
                }
                await gate.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
                if (id == ids[0])
                {
                    await releaseFirst.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
                }
                if (id == ids[^1])
                {
                    finishedOthers.SetResult();
                }
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($$$"""[{"metadata":{"id":"{{{id}}}"}}]""")
                };
            };
            var options = new ChartBatchOptions { BatchSize = 1, MaxConcurrency = 2 };
            var fetch = session.Client.Charts.GetInfosAsync(ids, options);
            await firstTwo.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(2, Volatile.Read(ref started));
            gate.SetResult();
            await finishedOthers.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(fetch.IsCompleted);
            releaseFirst.SetResult();
            var result = await fetch;
            Assert.Equal(ids, result.Value!.Select(info => info.Metadata.Id));
        }

        /// <summary>Checks that a failure discards earlier batches and stops pending work.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task FailedBatchCannotBecomeAPartialSnapshot()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """[{"metadata":{"id":"11111111-1111-4111-8111-111111111111"}}]""");
            session.Api.Enqueue(HttpStatusCode.ServiceUnavailable, "busy", "text/plain");
            var options = new ChartBatchOptions { BatchSize = 1, MaxConcurrency = 1 };
            var result = await session.Client.Charts.GetInfosAsync([TestSession.ChartId, Guid.NewGuid(), Guid.NewGuid()], options);
            Assert.False(result.IsSuccess);
            Assert.Null(result.Value);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, result.StatusCode);
            Assert.False(result.Error!.OutcomeUnknown);
            Assert.Equal(2, session.Api.Requests.Length);
        }

        /// <summary>Checks rejection of a malformed, null, unrequested or duplicate item.</summary>
        /// <param name="body">The synthetic invalid response.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("null")]
        [InlineData("[null]")]
        [InlineData("[{}]")]
        [InlineData("[{\"metadata\":null}]")]
        [InlineData("[{\"metadata\":{\"id\":\"22222222-2222-4222-8222-222222222222\"}}]")]
        [InlineData("[{\"metadata\":{\"id\":\"11111111-1111-4111-8111-111111111111\"}},{\"metadata\":{\"id\":\"11111111-1111-4111-8111-111111111111\"}}]")]
        public async Task RejectsInconsistentAnswers(string body)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, body);
            var result = await session.Client.Charts.GetInfosAsync([TestSession.ChartId]);
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.False(result.Error.OutcomeUnknown);
        }

        /// <summary>Checks cooperative cancellation of in-flight and queued batches.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CancellingOneRunStopsWorkers()
        {
            using var session = new TestSession();
            using var cancellation = new CancellationTokenSource();
            session.Api.Respond = async (_, token) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(5), token);
                throw new TimeoutException("The cancellation token did not reach the handler.");
            };
            var work = session.Client.Charts.GetInfosAsync([Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()],
                new ChartBatchOptions { MaxConcurrency = 2, BatchSize = 1 }, cancellation.Token);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => work);
            Assert.Equal(2, session.Api.Requests.Length);
        }
    }
}
