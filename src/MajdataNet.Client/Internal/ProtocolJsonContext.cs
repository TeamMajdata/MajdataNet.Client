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
    internal sealed partial class ProtocolJsonContext : JsonSerializerContext
    {
    }
}
