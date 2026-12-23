using System;
using System.Globalization;
using System.Text;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Builds a relative API path with individually encoded, repeatable query parameters.</summary>
    internal sealed class QueryString
    {
        /// <summary>Stores the relative path and encoded query.</summary>
        private readonly StringBuilder _builder;

        /// <summary>Separates the next name from the path or preceding parameter.</summary>
        private char _separator = '?';

        /// <summary>Starts with a fixed relative route.</summary>
        /// <param name="path">A route without a query string.</param>
        internal QueryString(string path)
        {
            _builder = new StringBuilder(path);
        }

        /// <summary>Appends one raw string value unless it is null.</summary>
        /// <param name="name">A constant query key.</param>
        /// <param name="value">An unescaped value.</param>
        internal void Add(string name, string? value)
        {
            if (value is not null)
            {
                _builder.Append(_separator).Append(name).Append('=').Append(Uri.EscapeDataString(value));
                _separator = '&';
            }
        }

        /// <summary>Appends an invariant integer parameter.</summary>
        /// <param name="name">A constant query key.</param>
        /// <param name="value">The integer value.</param>
        internal void Add(string name, int value)
        {
            Add(name, value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Appends one parameter per element.</summary>
        /// <param name="name">A constant query key.</param>
        /// <param name="values">Unescaped values in order.</param>
        internal void AddRange(string name, string[] values)
        {
            foreach (var value in values)
            {
                Add(name, value);
            }
        }

        /// <summary>Adds validated zero-based paging parameters.</summary>
        /// <param name="page">Zero-based page index.</param>
        /// <param name="pageSize">Requested page size.</param>
        /// <exception cref="ArgumentOutOfRangeException">A paging argument is invalid.</exception>
        internal void AddPage(int page, int pageSize)
        {
            if (page < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(page));
            }
            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize));
            }
            Add("page", page);
            Add("pageSize", pageSize);
        }

        /// <summary>Returns the relative URI.</summary>
        /// <returns>The path and encoded parameters.</returns>
        public override string ToString()
        {
            return _builder.ToString();
        }
    }
}
