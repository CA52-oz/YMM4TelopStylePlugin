using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.ItemEditor;
using YukkuriMovieMaker.Plugin.Effects;

namespace DecorationHub;

public sealed class TransformSettings : Animatable
{
    private VideoEffectBase skew = DecorationCatalog.CreateTransform("SkewEffect");
    private VideoEffectBase zoom = CreateZoom();
    private bool skewEnabled;
    private bool zoomEnabled;

    public bool SkewEnabled { get => skewEnabled; set => Set(ref skewEnabled, value); }
    public bool ZoomEnabled { get => zoomEnabled; set => Set(ref zoomEnabled, value); }

    [JsonConverter(typeof(TransformEffectConverter))]
    public VideoEffectBase Skew { get => skew; set => Set(ref skew, value); }

    [JsonConverter(typeof(TransformEffectConverter))]
    public VideoEffectBase Zoom { get => zoom; set => Set(ref zoom, value); }

    [JsonIgnore]
    public string UiKey { get; } = Guid.NewGuid().ToString("N");

    public IEnumerable<VideoEffectBase> ActiveEffects()
    {
        if (SkewEnabled) yield return Skew;
        if (ZoomEnabled) yield return Zoom;
    }

    public IEnumerable<VideoEffectBase> ExoEffects()
    {
        if (ZoomEnabled) yield return Zoom;
    }

    protected override IEnumerable<IAnimatable> GetAnimatables() => [Skew, Zoom];

    private static VideoEffectBase CreateZoom()
    {
        var effect = DecorationCatalog.CreateTransform("ZoomEffect");
        GetAnimation(effect, "Zoom").SetFirstValue(100);
        return effect;
    }

    internal static Animation GetAnimation(VideoEffectBase effect, string property)
        => (Animation)(effect.GetType().GetProperty(property)?.GetValue(effect)
            ?? throw new InvalidOperationException($"{property} が見つかりません。"));
}

public sealed class ZoomSettings : Animatable
{
    private readonly Animation? x;
    private readonly Animation? y;

    public ZoomSettings(VideoEffectBase effect)
    {
        x = TransformSettings.GetAnimation(effect, "ZoomX");
        y = TransformSettings.GetAnimation(effect, "ZoomY");
    }

    [Display(GroupName = "拡大縮小", Name = "横方向", Description = "横方向の拡大率")]
    [AnimationSlider("F1", "%", 0, 200)]
    public Animation X => x!;

    [Display(GroupName = "拡大縮小", Name = "縦方向", Description = "縦方向の拡大率")]
    [AnimationSlider("F1", "%", 0, 200)]
    public Animation Y => y!;

    protected override IEnumerable<IAnimatable> GetAnimatables() => x is null || y is null ? [] : [x, y];
}

public sealed class TransformEffectConverter : JsonConverter<VideoEffectBase>
{
    public override void WriteJson(JsonWriter writer, VideoEffectBase? value, JsonSerializer serializer)
    {
        if (value is null) { writer.WriteNull(); return; }
        var kind = value.GetType().Name;
        if (kind is not ("SkewEffect" or "ZoomEffect")) throw new JsonSerializationException("不明な変形です。");
        new JObject { ["kind"] = kind, ["settings"] = JObject.FromObject(value, serializer) }.WriteTo(writer);
    }

    public override VideoEffectBase? ReadJson(JsonReader reader, Type objectType, VideoEffectBase? existingValue,
        bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;
        var data = JObject.Load(reader);
        var effect = DecorationCatalog.CreateTransform((string?)data["kind"] ?? "");
        if (data["settings"] is JObject settings)
            using (var settingsReader = settings.CreateReader()) serializer.Populate(settingsReader, effect);
        return effect;
    }
}
