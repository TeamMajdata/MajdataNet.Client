using MajdataNet.Client.Models;
using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Supplies the wire contracts compiled into the SDK, including array roots.</summary>
    [JsonSourceGenerationOptions(
        GenerationMode = JsonSourceGenerationMode.Metadata,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        RespectNullableAnnotations = true)]
    [JsonSerializable(typeof(ServerInfo))]
    [JsonSerializable(typeof(Chart[]), TypeInfoPropertyName = "Charts")]
    [JsonSerializable(typeof(Guid[]), TypeInfoPropertyName = "ChartIds")]
    [JsonSerializable(typeof(ChartInfo))]
    [JsonSerializable(typeof(ChartInfo[]), TypeInfoPropertyName = "ChartInfos")]
    [JsonSerializable(typeof(ChartChanges))]
    [JsonSerializable(typeof(ApiStatus))]
    [JsonSerializable(typeof(UserProfile))]
    [JsonSerializable(typeof(AccountScore[]), TypeInfoPropertyName = "AccountScores")]
    [JsonSerializable(typeof(FavoriteCollection[]), TypeInfoPropertyName = "FavoriteCollections")]
    [JsonSerializable(typeof(MachineRegistration))]
    [JsonSerializable(typeof(MachineInfo))]
    [JsonSerializable(typeof(AuthorizationRequest))]
    [JsonSerializable(typeof(AuthorizationCheck))]
    [JsonSerializable(typeof(ScoreRequest))]
    [JsonSerializable(typeof(LegacyScoreRequest))]
    [JsonSerializable(typeof(ChartLeaderboard))]
    [JsonSerializable(typeof(InteractionSummary))]
    [JsonSerializable(typeof(VoteRequest))]
    [JsonSerializable(typeof(VoteResult))]
    [JsonSerializable(typeof(CommentPage))]
    [JsonSerializable(typeof(CommentRequest))]
    [JsonSerializable(typeof(Comment))]
    [JsonSerializable(typeof(SettingsReceipt))]
    [JsonSerializable(typeof(ImpressionReport))]
    internal sealed partial class ProtocolJsonContext : JsonSerializerContext
    {
    }
}
