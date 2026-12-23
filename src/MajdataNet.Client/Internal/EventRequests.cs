using MajdataNet.Client.Models;
using System;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Applies event and application rules shared between organizers and administrators.</summary>
    internal static class EventRequests
    {
        /// <summary>Checks an event slug, including the reserved application route.</summary>
        /// <param name="eventId">The public event slug.</param>
        /// <returns>The valid slug.</returns>
        /// <exception cref="ArgumentException">The identifier is invalid or reserved.</exception>
        internal static string Id(string eventId)
        {
            ApiInput.Text(eventId, nameof(eventId));
            if (eventId.Length > 64 || eventId.Equals("applications", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid or reserved event identifier.", nameof(eventId));
            }
            for (var i = 0; i < eventId.Length; i++)
            {
                var character = eventId[i];
                if (character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9')
                {
                    continue;
                }
                if (i == 0 || character is not ('.' or '_' or '-'))
                {
                    throw new ArgumentException("Invalid character in event identifier.", nameof(eventId));
                }
            }
            return eventId;
        }

        /// <summary>Checks the required fields before sending an event or a proposal.</summary>
        /// <param name="draft">The new event details.</param>
        /// <param name="requireId">Whether the operation requires the ID in the JSON body.</param>
        /// <exception cref="ArgumentException">A field is invalid or the interval is empty at millisecond precision.</exception>
        internal static void Validate(EventDraft draft, bool requireId)
        {
            ApiInput.Required(draft, nameof(draft));
            if (requireId || draft.Id is not null)
            {
                Id(draft.Id ?? string.Empty);
            }
            ApiInput.Text(draft.Title, nameof(draft));
            ApiInput.Text(draft.Asset, nameof(draft));
            ApiInput.Text(draft.Alt, nameof(draft));
            ApiInput.Text(draft.ImageKey, nameof(draft));
            ApiInput.Required(draft.Description, nameof(draft));
            TypeName(draft.Type);
            ValidateCategory(draft.Category);
            if (draft.EndDate.ToUnixTimeMilliseconds() <= draft.CreateDate.ToUnixTimeMilliseconds())
            {
                throw new ArgumentException("The end must be later than the start.", nameof(draft));
            }
        }

        /// <summary>Builds the event listing route with a separate query key for each status.</summary>
        /// <param name="query">Optional event filters.</param>
        /// <returns>The relative event listing URI.</returns>
        /// <exception cref="ArgumentException">A filter is invalid.</exception>
        internal static string List(EventQuery? query)
        {
            var path = new QueryString("event");
            if (query?.Type is { } type)
            {
                path.Add("type", TypeName(type));
            }
            if (query?.Category is { } category)
            {
                ValidateCategory(category);
                path.Add("category", (int)category);
            }
            if (query?.Statuses is { } statuses)
            {
                foreach (var status in statuses)
                {
                    path.Add("status", status switch
                    {
                        EventStatus.Upcoming => "upcoming",
                        EventStatus.Ongoing => "ongoing",
                        EventStatus.Ended => "ended",
                        _ => throw new ArgumentOutOfRangeException(nameof(query))
                    });
                }
            }
            return path.ToString();
        }

        /// <summary>Builds an application listing route for a specific role.</summary>
        /// <param name="route">The organizer or administrator route.</param>
        /// <param name="statuses">The requested application states.</param>
        /// <returns>The relative application listing URI.</returns>
        /// <exception cref="ArgumentOutOfRangeException">A status is invalid.</exception>
        internal static string Applications(string route, ApplicationStatus[]? statuses)
        {
            var path = new QueryString(route);
            if (statuses is not null)
            {
                foreach (var status in statuses)
                {
                    path.Add("status", status switch
                    {
                        ApplicationStatus.Pending => "pending",
                        ApplicationStatus.Approved => "approved",
                        ApplicationStatus.Rejected => "rejected",
                        ApplicationStatus.Withdrawn => "withdrawn",
                        _ => throw new ArgumentOutOfRangeException(nameof(statuses))
                    });
                }
            }
            return path.ToString();
        }

        /// <summary>Checks the documented category range.</summary>
        /// <param name="category">The numeric event category.</param>
        /// <exception cref="ArgumentOutOfRangeException">The category is invalid.</exception>
        private static void ValidateCategory(EventCategory category)
        {
            if (category is < EventCategory.University or > EventCategory.Season)
            {
                throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        /// <summary>Returns the name used by the public listing filter.</summary>
        /// <param name="type">The target type.</param>
        /// <returns>The type name for the query string.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The type is invalid.</exception>
        private static string TypeName(EventType type)
        {
            return type switch
            {
                EventType.OuterLink => "outerLink",
                EventType.EventTag => "eventTag",
                EventType.Space => "space",
                EventType.Season => "season",
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }
    }
}
