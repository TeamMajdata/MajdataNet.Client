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
    [JsonSerializable(typeof(string))]
    [JsonSerializable(typeof(string[]), TypeInfoPropertyName = "Strings")]
    [JsonSerializable(typeof(UserBrief[]), TypeInfoPropertyName = "UserBriefs")]
    [JsonSerializable(typeof(SessionInfo))]
    [JsonSerializable(typeof(SessionInfo[]), TypeInfoPropertyName = "Sessions")]
    [JsonSerializable(typeof(RecentPlay[]), TypeInfoPropertyName = "RecentPlays")]
    [JsonSerializable(typeof(FavoriteCollection))]
    [JsonSerializable(typeof(MachineAuthorizationInfo))]
    [JsonSerializable(typeof(CollectionSummary[]), TypeInfoPropertyName = "CollectionSummaries")]
    [JsonSerializable(typeof(SongCollection))]
    [JsonSerializable(typeof(CreateCollectionRequest))]
    [JsonSerializable(typeof(CollectionUpdate))]
    [JsonSerializable(typeof(CollectionUpdateResult))]
    [JsonSerializable(typeof(TransferInfo))]
    [JsonSerializable(typeof(TransferPreview))]
    [JsonSerializable(typeof(CoauthorList))]
    [JsonSerializable(typeof(CoauthorPreview))]
    [JsonSerializable(typeof(InvitationReceipt))]
    [JsonSerializable(typeof(InvitationTarget))]
    [JsonSerializable(typeof(InvitationDecision))]
    [JsonSerializable(typeof(Chart))]
    [JsonSerializable(typeof(ChartHashStatus))]
    [JsonSerializable(typeof(ChartRadar))]
    [JsonSerializable(typeof(TagChanges))]
    [JsonSerializable(typeof(LegacyInteraction))]
    [JsonSerializable(typeof(InteractionSummary[]), TypeInfoPropertyName = "InteractionSummaries")]
    [JsonSerializable(typeof(CommentThread))]
    [JsonSerializable(typeof(CommentDeletion))]
    [JsonSerializable(typeof(CommentVote))]
    [JsonSerializable(typeof(UserComments))]
    [JsonSerializable(typeof(LevelLeaderboard))]
    [JsonSerializable(typeof(PeriodLeaderboardQuery))]
    [JsonSerializable(typeof(PeriodRankingEntry[]), TypeInfoPropertyName = "PeriodRankingEntries")]
    [JsonSerializable(typeof(ScoreTotals))]
    [JsonSerializable(typeof(PlayerScoreTotal))]
    [JsonSerializable(typeof(PlayerRating))]
    [JsonSerializable(typeof(PlayHeatmap))]
    internal sealed partial class ProtocolJsonContext : JsonSerializerContext
    {
    }
}
