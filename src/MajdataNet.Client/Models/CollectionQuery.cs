#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Filters the collection catalog.</summary>
    public sealed class CollectionQuery
    {
        /// <summary>Gets or sets the search text.</summary>
        public string? Keyword { get; set; }

        /// <summary>Gets or sets the owner username.</summary>
        public string? CreatedBy { get; set; }

        /// <summary>Gets or sets the zero-based page number.</summary>
        public int Page { get; set; }

        /// <summary>Gets or sets the page size.</summary>
        public int PageSize { get; set; } = 30;
    }
}
