using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using System.Windows;
using Vortice.Direct2D1.Effects;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;
using YukkuriMovieMaker.Project.Effects;
using Newtonsoft.Json;

namespace DecorationHub;

[VideoEffect("テロップスタイル", ["装飾"], [])]
public sealed class DecorationHubEffect : VideoEffectBase
{
    private ImmutableList<DecorationEntry> decorations = [new DecorationEntry()];
    private TransformSettings transform = new();

    public override string Label => "テロップスタイル";

    [Display(GroupName = "変形", Name = "変形", Description = "文字の傾斜変形と拡大縮小を設定します。", Order = 0)]
    [TransformEditor]
    public TransformSettings Transform { get => transform; set => Set(ref transform, value); }

    [Display(GroupName = "装飾", Name = "装飾", Description = "装飾を追加します。", Order = 100)]
    [DecorationListEditor]
    public ImmutableList<DecorationEntry> Decorations
    {
        get => decorations;
        set => Set(ref decorations, value);
    }

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription)
        => Transform.ExoEffects().Concat(Decorations.SelectMany(entry => entry.ActiveEffects()))
            .Where(effect => effect.IsEnabled)
            .SelectMany(effect => effect.CreateExoVideoFilters(keyFrameIndex, exoOutputDescription));

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
        => new DecorationChainProcessor(devices, this);

    protected override IEnumerable<IAnimatable> GetAnimatables() => new IAnimatable[] { Transform }.Concat(Decorations);
}

public enum DecorationType
{
    Outline,
    Shadow,
    OutlineAndShadow,

    LongShadow,
    FillBackground,
    InnerOutline,
    InnerShadow,
    FrameLine,
    FillForeground,
}

public sealed class DecorationEntry : Animatable
{
    private DecorationType type;
    private OutlineEffect outline = CreateOutline();
    private ShadowEffect shadow = CreateShadow();
    private Dictionary<DecorationType, VideoEffectBase> additionalEffects = [];
    private readonly HashSet<VideoEffectBase> attached = [];
    private bool syncingBrush;

    public DecorationEntry() : this(DecorationType.Outline) { }

    public DecorationEntry(DecorationType type)
    {
        this.type = type;
        AttachEffect(outline, nameof(Outline));
        AttachEffect(shadow, nameof(Shadow));
        if (DecorationCatalog.IsAdditional(type))
            GetAdditional(type);
    }

    [Display(Name = "種類")]
    public DecorationType Type
    {
        get => type;
        set
        {
            if (DecorationCatalog.IsAdditional(value))
                GetAdditional(value);
            if (Set(ref type, value))
            {
                SyncSharedBrush();
                OnPropertyChanged(nameof(Effect));
            }
        }
    }

    public OutlineEffect Outline
    {
        get => outline;
        set
        {
            if (Set(ref outline, value))
            {
                AttachEffect(value, nameof(Outline));
                SyncSharedBrush();
            }
        }
    }

    public ShadowEffect Shadow
    {
        get => shadow;
        set
        {
            if (Set(ref shadow, value))
            {
                AttachEffect(value, nameof(Shadow));
                SyncSharedBrush();
            }
        }
    }

    [JsonProperty(ItemConverterType = typeof(AdditionalEffectConverter), ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public Dictionary<DecorationType, VideoEffectBase> AdditionalEffects
    {
        get => additionalEffects;
        set
        {
            var previous = additionalEffects;
            if (!Set(ref additionalEffects, value ?? []))
                return;
            UnSubscribeChildUndoRedoable(previous.Values);
            SubscribeChildUndoRedoable(additionalEffects.Values);
            foreach (var effect in additionalEffects.Values)
                AttachEffect(effect, nameof(AdditionalEffects));
            if (DecorationCatalog.IsAdditional(type) && !additionalEffects.ContainsKey(type))
                GetAdditional(type);
        }
    }

    [JsonIgnore]
    public VideoEffectBase Effect => Type switch
    {
        DecorationType.Outline or DecorationType.OutlineAndShadow => Outline,
        DecorationType.Shadow => Shadow,
        _ => additionalEffects.TryGetValue(Type, out var effect) ? effect
            : throw new InvalidOperationException("装飾の設定が見つかりません。"),
    };

    [JsonIgnore]
    public bool IsExpanded { get; set; } = true;

    [JsonIgnore]
    public string UiKey { get; } = Guid.NewGuid().ToString("N");

    public IEnumerable<VideoEffectBase> ActiveEffects()
    {
        if (Type == DecorationType.OutlineAndShadow)
        {
            yield return Outline;
            yield return Shadow;
        }
        else
            yield return Effect;
    }

    public void SyncSharedBrush()
    {
        if (Type != DecorationType.OutlineAndShadow || syncingBrush)
            return;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(new Action(SyncSharedBrush));
            return;
        }
        var source = Outline.StrokeBrush;
        var target = Shadow.Brush;
        if (target.Type == source.Type && ReferenceEquals(target.Parameter, source.Parameter))
            return;
        syncingBrush = true;
        try
        {
            target.Type = source.Type;
            target.Parameter = source.Parameter;
        }
        finally { syncingBrush = false; }
    }

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context) => SyncSharedBrush();

    private VideoEffectBase GetAdditional(DecorationType kind)
    {
        if (additionalEffects.TryGetValue(kind, out var effect))
            return effect;
        effect = DecorationCatalog.Create(kind);
        AdditionalEffects = new Dictionary<DecorationType, VideoEffectBase>(additionalEffects) { [kind] = effect };
        return effect;
    }

    protected override IEnumerable<IAnimatable> GetAnimatables()
        => new IAnimatable[] { Outline, Shadow }.Concat(AdditionalEffects.Values);

    private void AttachEffect(VideoEffectBase effect, string property)
    {
        if (attached.Add(effect))
        {
            effect.PropertyChanged += (_, _) =>
            {
                if (effect is OutlineEffect) SyncSharedBrush();
                OnPropertyChanged(property);
            };
            if (effect is OutlineEffect outlineEffect)
                outlineEffect.StrokeBrush.PropertyChanged += (_, _) => SyncSharedBrush();
        }
    }

    private static OutlineEffect CreateOutline()
    {
        var effect = new OutlineEffect();
        effect.StrokeThickness.SetFirstValue(3);
        effect.Blur.SetFirstValue(0);
        effect.Opacity.SetFirstValue(100);
        return effect;
    }

    private static ShadowEffect CreateShadow()
    {
        var effect = new ShadowEffect();
        effect.X.SetFirstValue(0);
        effect.Y.SetFirstValue(0);
        effect.Blur.SetFirstValue(0);
        effect.Opacity.SetFirstValue(100);
        return effect;
    }
}

internal sealed class DecorationChainProcessor : IVideoEffectProcessor
{
    private readonly IGraphicsDevicesAndContext devices;
    private readonly DecorationHubEffect hub;
    private readonly Composite outputEffect;
    private readonly List<(VideoEffectBase Effect, IVideoEffectProcessor Processor)> nodes = [];
    private VideoEffectBase[] currentEffects = [];
    private bool[] routing = [];
    private Vortice.Direct2D1.ID2D1Image? input;

    public DecorationChainProcessor(IGraphicsDevicesAndContext devices, DecorationHubEffect hub)
    {
        this.devices = devices;
        this.hub = hub;
        outputEffect = new Composite(devices.DeviceContext) { InputCount = 1 };
        Output = outputEffect.Output;
    }

    public Vortice.Direct2D1.ID2D1Image Output { get; }

    public DrawDescription Update(EffectDescription effectDescription)
    {
        EnsureChain();
        var result = effectDescription.DrawDescription;
        foreach (var node in nodes)
            if (node.Effect.IsEnabled)
                result = node.Processor.Update(effectDescription with { DrawDescription = result });
        return result;
    }

    public void SetInput(Vortice.Direct2D1.ID2D1Image? input)
    {
        this.input = input;
        EnsureChain(forceReconnect: true);
    }

    private void EnsureChain(bool forceReconnect = false)
    {
        var effects = hub.Transform.ActiveEffects().Concat(hub.Decorations.SelectMany(entry => entry.ActiveEffects())).ToArray();
        if (!currentEffects.SequenceEqual(effects, ReferenceEqualityComparer.Instance))
        {
            outputEffect.SetInput(0, null, true);
            DisposeNodes();
            try
            {
                foreach (var effect in effects)
                    nodes.Add((effect, effect.CreateVideoEffect(devices)));
                currentEffects = effects;
            }
            catch { DisposeNodes(); throw; }
            forceReconnect = true;
        }

        var nextRouting = nodes.Select(node => node.Effect.IsEnabled).ToArray();
        if (!forceReconnect && routing.SequenceEqual(nextRouting)) return;
        routing = nextRouting;
        outputEffect.SetInput(0, null, true);
        foreach (var node in nodes) node.Processor.ClearInput();
        var current = input;
        foreach (var node in nodes)
        {
            if (!node.Effect.IsEnabled) continue;
            node.Processor.SetInput(current);
            current = node.Processor.Output;
        }
        outputEffect.SetInput(0, current, true);
    }

    public void ClearInput()
    {
        outputEffect.SetInput(0, null, true);
        foreach (var node in nodes) node.Processor.ClearInput();
        input = null;
    }

    public void Dispose()
    {
        outputEffect.SetInput(0, null, true);
        DisposeNodes();
        Output.Dispose();
        outputEffect.Dispose();
    }

    private void DisposeNodes()
    {
        foreach (var node in nodes.AsEnumerable().Reverse()) node.Processor.Dispose();
        nodes.Clear();
        currentEffects = [];
        routing = [];
    }
}
