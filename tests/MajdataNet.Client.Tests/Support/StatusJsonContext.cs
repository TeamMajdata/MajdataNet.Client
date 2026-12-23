using MajdataNet.Client.Models;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Tests.Support
{
    /// <summary>Exercises the success models from a consumer assembly with its own generated metadata.</summary>
    [JsonSourceGenerationOptions(
        GenerationMode = JsonSourceGenerationMode.Metadata,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(ApiStatus))]
    [JsonSerializable(typeof(CollectionUpdateResult))]
    internal sealed partial class StatusJsonContext : JsonSerializerContext
    {
    }
}
