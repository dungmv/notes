using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Notes;

// Rust requests have explicit wire keys and heterogeneous values (including nested edits).
internal sealed class WireObject : Dictionary<string, object?>;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(WireObject))]
[JsonSerializable(typeof(WireObject[][]))]
[JsonSerializable(typeof(object[]))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(uint))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(ulong))]
[JsonSerializable(typeof(Cell))]
[JsonSerializable(typeof(EditorSnapshot))]
[JsonSerializable(typeof(EditorUpdate))]
[JsonSerializable(typeof(NoteItem[]))]
[JsonSerializable(typeof(FolderItem[]))]
[JsonSerializable(typeof(TextMatch[]))]
[JsonSerializable(typeof(MainPage.TagCountDto[]))]
[JsonSerializable(typeof(MainPage.EditableTags))]
[JsonSerializable(typeof(ImageDataDto))]
[JsonSerializable(typeof(LockStatusDto))]
[JsonSerializable(typeof(SyncStatusDto))]
[JsonSerializable(typeof(AuthSuccessDto))]
[JsonSerializable(typeof(DeviceInfoDto[]))]
[JsonSerializable(typeof(SyncRunResultDto))]
internal partial class WireJson : JsonSerializerContext
{
    internal static string Encode(WireObject request) => JsonSerializer.Serialize(request, Default.WireObject);

    internal static T Decode<T>(JsonElement reply) =>
        reply.Deserialize((JsonTypeInfo<T>?)Default.GetTypeInfo(typeof(T))
            ?? throw new NotSupportedException($"Missing JSON metadata for {typeof(T)}"))!;
}

// Files written by previous releases use the original PascalCase property names.
[JsonSerializable(typeof(StartupWindowSize))]
[JsonSerializable(typeof(SavedSyncSecrets))]
internal partial class SettingsJson : JsonSerializerContext;
