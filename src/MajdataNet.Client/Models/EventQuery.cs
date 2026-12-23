using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Filters the public event list.</summary>
    public sealed class EventQuery
    {
        /// <summary>Gets or sets an optional navigation type.</summary>
        public EventType? Type { get; set; }

        /// <summary>Gets or sets an optional category.</summary>
        public EventCategory? Category { get; set; }

        /// <summary>Gets or sets the statuses to include, or an empty array for all.</summary>
        public EventStatus[] Statuses { get; set; } = Array.Empty<EventStatus>();
    }
}
