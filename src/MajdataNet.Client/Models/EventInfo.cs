using MajdataNet.Client.Internal;
using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a published or proposed event.</summary>
    public sealed class EventInfo
    {
        /// <summary>Gets or sets the public event identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the navigation target type.</summary>
        public EventType Type { get; set; }

        /// <summary>Gets or sets the URL, tag or resource identifier.</summary>
        public string Asset { get; set; } = string.Empty;

        /// <summary>Gets or sets the banner key returned by image upload.</summary>
        public string ImageKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the banner alternative text.</summary>
        public string Alt { get; set; } = string.Empty;

        /// <summary>Gets or sets the public event title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the numeric category.</summary>
        public EventCategory Category { get; set; }

        /// <summary>Gets or sets the event start time.</summary>
        [JsonConverter(typeof(MillisecondTimestampConverter))]
        public DateTimeOffset CreateDate { get; set; }

        /// <summary>Gets or sets the event end time.</summary>
        [JsonConverter(typeof(MillisecondTimestampConverter))]
        public DateTimeOffset EndDate { get; set; }

        /// <summary>Gets or sets the description, which may be empty.</summary>
        public string Description { get; set; } = string.Empty;
    }
}
