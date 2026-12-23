using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The identifier of a new or previously pending invitation.</summary>
    public sealed class InvitationReceipt
    {
        /// <summary>Gets or sets the unique invitation event identifier.</summary>
        [JsonRequired]
        public Guid EventId { get; set; }
    }
}
