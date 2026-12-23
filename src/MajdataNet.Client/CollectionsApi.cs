using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Browses and manages ordered song collections.</summary>
    public sealed class CollectionsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal CollectionsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads the playable chart hashes for a visible collection.</summary>
        /// <param name="collectionId">The collection identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The collection in service order or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<FavoriteCollection>> GetHashesAsync(string collectionId,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(collectionId, nameof(collectionId));
            return _transport.GetAsync($"collection/{id}/hashlist", ProtocolJsonContext.Default.FavoriteCollection, cancellationToken);
        }

        /// <summary>Reads the ordered chart identifiers for a visible collection.</summary>
        /// <param name="collectionId">The collection identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The collection in service order or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<SongCollection>> GetSongsAsync(string collectionId,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(collectionId, nameof(collectionId));
            return _transport.GetAsync($"collection/{id}/songlist", ProtocolJsonContext.Default.SongCollection, cancellationToken);
        }

        /// <summary>Searches public collections and any private collections visible to the session.</summary>
        /// <param name="query">Optional filters and zero-based paging.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A page of collection summaries or an error.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The page is negative or the page size is less than one.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<CollectionSummary[]>> ListAsync(CollectionQuery? query = null,
            CancellationToken cancellationToken = default)
        {
            query ??= new CollectionQuery();
            var path = new QueryString("collection/list");
            path.Add("keyword", query.Keyword);
            path.Add("createdBy", query.CreatedBy);
            path.AddPage(query.Page, query.PageSize);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.CollectionSummaries, cancellationToken);
        }

        /// <summary>Creates an empty collection for the session owner.</summary>
        /// <param name="collection">The name, visibility and optional description.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The new collection or an error.</returns>
        /// <exception cref="ArgumentException">The collection is null or its name is blank.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<SongCollection>> CreateAsync(CreateCollectionRequest collection,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(collection, nameof(collection));
            ApiInput.Text(collection.Name, nameof(collection));
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, "collection/create", ApiJson.Content(collection, json.CreateCollectionRequest));
            return _transport.SendJsonAsync(request, json.SongCollection, cancellationToken);
        }

        /// <summary>Deletes a collection owned by the current account.</summary>
        /// <param name="collectionId">The collection identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The deletion outcome.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> DeleteAsync(string collectionId, CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(collectionId, nameof(collectionId));
            var request = _transport.Request(HttpMethod.Post, $"collection/{id}/destroy");
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Changes a collection, optionally replacing the complete ordered list of chart IDs.</summary>
        /// <param name="collectionId">The collection identifier.</param>
        /// <param name="update">The fields to change. Supply an empty array to clear the collection.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The status and resulting collection or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment, or the update is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<CollectionUpdateResult>> UpdateAsync(string collectionId, CollectionUpdate update,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(collectionId, nameof(collectionId));
            ApiInput.Required(update, nameof(update));
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Put, $"collection/{id}/modify", ApiJson.Content(update, json.CollectionUpdate));
            return _transport.SendJsonAsync(request, json.CollectionUpdateResult, cancellationToken);
        }
    }
}
