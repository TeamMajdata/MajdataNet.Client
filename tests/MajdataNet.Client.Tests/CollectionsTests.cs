using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies collection listings, full replacements, favorite operations and hash compatibility.</summary>
    public sealed class CollectionsTests
    {
        /// <summary>Verifies POST account/favorite/collection/diff and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task FavoriteAddPostsAnArrayOfIdentifiers()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":114514,\"message\":\"Ok\"}");

            var result = await session.Client.Account.AddFavoritesAsync(new[] { Samples.Id });

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/account/favorite/collection/diff");
            request.AssertJson("""["0123456789abcdef01234567"]""");
            Assert.Equal(ApiReturnCode.Success, result.Value!.Code);
        }

        /// <summary>Verifies DELETE account/favorite/collection/diff and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task FavoriteRemovalRetainsItsDeleteBody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":114514,\"message\":\"Ok\"}");

            var result = await session.Client.Account.RemoveFavoritesAsync(new[] { Samples.Id });

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/account/favorite/collection/diff");
            request.AssertJson("""["0123456789abcdef01234567"]""");
            Assert.Equal("Ok", result.Value!.Message);
        }

        /// <summary>Verifies GET collection/{collectionId}/hashlist and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task HashListReadsTheLegacySongHashsSpelling()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"id\":\"0123456789abcdef01234567\",\"songHashs\":[\"a/b=\",\"track\"]}");

            var result = await session.Client.Collections.GetHashesAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/collection/0123456789abcdef01234567/hashlist");
            Assert.Null(request.Body);
            Assert.Equal(new[] { "a/b=", "track" }, result.Value!.SongHashes);
        }

        /// <summary>Verifies GET collection/{collectionId}/songlist and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SongListReadsGuidItemsAndNumericVisibility()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","name":"List","createdBy":"demo","description":"","count":1,
                "items":["11111111-1111-4111-8111-111111111111"],"visibility":1}
                """);

            var result = await session.Client.Collections.GetSongsAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/collection/0123456789abcdef01234567/songlist");
            Assert.Null(request.Body);
            Assert.Equal(TestSession.ChartId, Assert.Single(result.Value!.Items));
            Assert.Equal(CollectionVisibility.Public, result.Value.Visibility);
        }

        /// <summary>Verifies GET collection/list and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ListEscapesBothFiltersAndUsesZeroBasedPaging()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","createdBy":"demo","name":"List","count":8}]
                """);
            var query = new CollectionQuery
            {
                Keyword = "a&b",
                CreatedBy = "de+mo",
                Page = 0,
                PageSize = 7
            };

            var result = await session.Client.Collections.ListAsync(query);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/collection/list?keyword=a%26b&createdBy=de%2Bmo&page=0&pageSize=7");
            Assert.Null(request.Body);
            Assert.Equal(8, Assert.Single(result.Value!).Count);
        }

        /// <summary>Verifies POST collection/create and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CreatePreservesExplicitPrivateVisibilityAndOmitsNullFields()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","name":"List","createdBy":"demo","description":"","count":0,"items":[],
                "visibility":0}
                """);
            var collection = new CreateCollectionRequest
            {
                Name = "List"
            };

            var result = await session.Client.Collections.CreateAsync(collection);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/collection/create");
            request.AssertJson("""{"name":"List","visibility":0}""");
            Assert.Empty(result.Value!.Items);
            Assert.Equal(CollectionVisibility.Private, result.Value.Visibility);
        }

        /// <summary>Verifies POST collection/{collectionId}/destroy and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DestroyPostsWithoutABody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);

            var result = await session.Client.Collections.DeleteAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/collection/0123456789abcdef01234567/destroy");
            Assert.Null(request.Body);
        }

        /// <summary>Verifies PUT collection/{collectionId}/modify and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UpdateCanClearItemsAndDescriptionWithoutRenaming()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"code":114514,"message":"Ok","collection":{"id":"0123456789abcdef01234567","name":"List","createdBy":"demo",
                "description":"","count":0,"items":[],"visibility":1}}
                """);
            var update = new CollectionUpdate
            {
                Description = string.Empty,
                Items = Array.Empty<Guid>()
            };

            var result = await session.Client.Collections.UpdateAsync(Samples.Id, update);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/collection/0123456789abcdef01234567/modify");
            request.AssertJson("""{"description":"","items":[]}""");
            Assert.Equal(ApiReturnCode.Success, result.Value!.Code);
            Assert.Empty(result.Value.Collection.Items);
        }
    }
}
