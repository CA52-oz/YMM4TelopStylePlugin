using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YukkuriMovieMaker.Plugin.Effects;
using YukkuriMovieMaker.Project.Effects;

namespace DecorationHub;

internal static class DecorationCatalog
{
    private static readonly Dictionary<DecorationType, string> Types = new()
    {

        [DecorationType.LongShadow] = "YukkuriMovieMaker.Plugin.Community.Effect.Video.LongShadow.LongShadowEffect",
        [DecorationType.FillBackground] = "YukkuriMovieMaker.Project.Effects.FillBackgroundEffect",
        [DecorationType.InnerOutline] = "YukkuriMovieMaker.Plugin.Community.Effect.Video.InnerOutline.InnerOutlineEffect",
        [DecorationType.InnerShadow] = "YukkuriMovieMaker.Project.Effects.InnerShadowEffect",
        [DecorationType.FrameLine] = "YukkuriMovieMaker.Project.Effects.FrameLineEffect",
        [DecorationType.FillForeground] = "YukkuriMovieMaker.Project.Effects.FillForegroundEffect",
    };

    public static bool IsAdditional(DecorationType type) => Types.ContainsKey(type);

    public static VideoEffectBase Create(DecorationType type)
    {
        if (!Types.TryGetValue(type, out var name))
            throw new ArgumentOutOfRangeException(nameof(type));
        var assembly = name.StartsWith("YukkuriMovieMaker.Plugin.Community.", StringComparison.Ordinal)
            ? AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "YukkuriMovieMaker.Plugin.Community")
                ?? Assembly.Load("YukkuriMovieMaker.Plugin.Community")
            : typeof(OutlineEffect).Assembly;
        var effectType = assembly.GetType(name, throwOnError: true)!;
        return Activator.CreateInstance(effectType, nonPublic: true) as VideoEffectBase
            ?? throw new InvalidOperationException($"{name} を生成できませんでした。");
    }

    public static DecorationType GetKind(VideoEffectBase effect)
        => Types.First(pair => pair.Value == effect.GetType().FullName).Key;

    public static VideoEffectBase CreateTransform(string name)
    {
        if (name is not ("SkewEffect" or "ZoomEffect"))
            throw new ArgumentOutOfRangeException(nameof(name));
        var type = typeof(OutlineEffect).Assembly.GetType("YukkuriMovieMaker.Project.Effects." + name, true)!;
        return Activator.CreateInstance(type, nonPublic: true) as VideoEffectBase
            ?? throw new InvalidOperationException($"{name} を生成できませんでした。");
    }
}

public sealed class AdditionalEffectConverter : JsonConverter<VideoEffectBase>
{
    public override void WriteJson(JsonWriter writer, VideoEffectBase? value, JsonSerializer serializer)
    {
        if (value is null) { writer.WriteNull(); return; }
        var data = new JObject
        {
            ["kind"] = DecorationCatalog.GetKind(value).ToString(),
            ["settings"] = JObject.FromObject(value, serializer),
        };
        data.WriteTo(writer);
    }

    public override VideoEffectBase? ReadJson(JsonReader reader, Type objectType, VideoEffectBase? existingValue,
        bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;
        var data = JObject.Load(reader);
        if (!Enum.TryParse<DecorationType>((string?)data["kind"], out var kind) || !DecorationCatalog.IsAdditional(kind))
            throw new JsonSerializationException("不明な装飾の種類です。");
        var effect = DecorationCatalog.Create(kind);
        if (data["settings"] is JObject settings)
            using (var settingsReader = settings.CreateReader()) serializer.Populate(settingsReader, effect);
        return effect;
    }
}
