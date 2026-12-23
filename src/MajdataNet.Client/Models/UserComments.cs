using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>One page of visible comments by an account, without nested replies.</summary>
    public sealed class UserComments
    {
        /// <summary>Gets or sets the comments on this page.</summary>
        [JsonRequired]
        public Comment[] Items { get; set; } = Array.Empty<Comment>();

        /// <summary>Gets or sets the total number of visible comments.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets the one-based page number.</summary>
        public int Page { get; set; }

        /// <summary>Gets or sets the maximum number of items per page.</summary>
        public int PageSize { get; set; }
    }
}
