using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Plugin.Brush;
using YukkuriMovieMaker.Project;
using YukkuriMovieMaker.Project.Effects;
using YukkuriMovieMaker.Plugin.Community.Effect.Video.InnerOutline;
using YukkuriMovieMaker.ItemEditor;

namespace DecorationHub;

public sealed class OutlineSettings : Animatable, IDisposable
{
    private readonly OutlineEffect effect;

    public OutlineSettings(OutlineEffect effect)
    {
        this.effect = effect;
        effect.PropertyChanged += EffectChanged;
    }

    [Display(GroupName = "縁取り", Name = "太さ", Description = "線の太さ")]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation Thickness => effect.StrokeThickness;

    [Display(GroupName = "縁取り", Name = "ぼかし", Description = "線をぼかす")]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation Blur => effect.Blur;

    [Display(GroupName = "縁取り", Name = "不透明度", Description = "縁の不透明度")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation Opacity => effect.Opacity;

    [Display(GroupName = "縁取り", Name = "角縁取り", Description = "角ばった縁取りにします")]
    [ToggleSlider]
    [YMM4Only]
    public bool IsAngular { get => effect.IsAngular; set => effect.IsAngular = value; }

    [Display(GroupName = "縁取り", Name = "縁のみ", Description = "縁のみ")]
    [ToggleSlider]
    public bool IsOutlineOnly { get => effect.IsOutlineOnly; set => effect.IsOutlineOnly = value; }

    // Animatable のコンストラクターからも呼ばれるため、effect の代入前を扱う。
    protected override IEnumerable<IAnimatable> GetAnimatables()
        => effect is null ? [] : [Thickness, Blur, Opacity];

    private void EffectChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsAngular));
        OnPropertyChanged(nameof(IsOutlineOnly));
    }

    public void Dispose() => effect.PropertyChanged -= EffectChanged;
}

public sealed class ShadowSettings : Animatable
{
    private readonly ShadowEffect effect;
    public ShadowSettings(ShadowEffect effect) => this.effect = effect;

    [Display(GroupName = "影", Name = "X座標", Description = "影の位置（横方向）")]
    [AnimationSlider("F1", "px", -100, 100)]
    public Animation X => effect.X;

    [Display(GroupName = "影", Name = "Y座標", Description = "影の位置（縦の位置）")]
    [AnimationSlider("F1", "px", -100, 100)]
    public Animation Y => effect.Y;

    [Display(GroupName = "影", Name = "不透明度", Description = "不透明度")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation Opacity => effect.Opacity;

    [Display(GroupName = "影", Name = "ぼかし", Description = "ぼかす範囲")]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation Blur => effect.Blur;

    protected override IEnumerable<IAnimatable> GetAnimatables()
        => effect is null ? [] : [X, Y, Opacity, Blur];
}

public sealed class PatternSettings : Animatable
{
    public PatternSettings(Brush brush) => Pattern = brush;

    [Display(GroupName = "模様", Name = "模様", AutoGenerateField = true)]
    public Brush Pattern { get; }

    protected override IEnumerable<IAnimatable> GetAnimatables()
        => Pattern is null ? [] : [Pattern];
}

public sealed class InnerOutlineSettings : Animatable
{
    private readonly InnerOutlineEffect effect;
    public InnerOutlineSettings(InnerOutlineEffect effect) => this.effect = effect;

    [Display(GroupName = "縁取り（内側）", Name = "太さ", Description = "線の太さ")]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation Thickness => effect.Thickness;

    [Display(GroupName = "縁取り（内側）", Name = "ぼかし", Description = "ぼかし")]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation Blur => effect.Blur;

    [Display(GroupName = "縁取り（内側）", Name = "不透明度", Description = "不透明度")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation Opacity => effect.Opacity;

    [Display(GroupName = "縁取り（内側）", Name = "合成モード", Description = "合成モード")]
    [EnumComboBox]
    public Blend Blend { get => effect.Blend; set => effect.Blend = value; }

    [Display(GroupName = "縁取り（内側）", Name = "角縁取り", Description = "角縁取り")]
    [ToggleSlider]
    public bool IsAngular { get => effect.IsAngular; set => effect.IsAngular = value; }

    [Display(GroupName = "縁取り（内側）", Name = "縁のみ", Description = "縁のみ")]
    [ToggleSlider]
    public bool IsOutlineOnly { get => effect.IsOutlineOnly; set => effect.IsOutlineOnly = value; }

    [Display(GroupName = "縁の模様", Name = "模様", AutoGenerateField = true)]
    public Brush Brush => effect.Brush;

    protected override IEnumerable<IAnimatable> GetAnimatables()
        => effect is null ? [] : [Thickness, Blur, Opacity, Brush];
}
