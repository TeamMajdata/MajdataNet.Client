using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies an account’s current login state.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<AccountState>))]
    public enum AccountState
    {
        /// <summary>Normal account.</summary>
        [JsonStringEnumMemberName("ok")]
        Ok = 0,

        /// <summary>Pending verification.</summary>
        [JsonStringEnumMemberName("pendingVerification")]
        PendingVerification = 1,

        /// <summary>Account access is suspended.</summary>
        [JsonStringEnumMemberName("banned")]
        Banned = 2
    }
}
