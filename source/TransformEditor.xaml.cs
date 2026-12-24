using System.Windows;
using System.Windows.Controls;
using YukkuriMovieMaker.Commons;

namespace DecorationHub;

public partial class TransformEditor : UserControl, IPropertyEditorControl2
{
    public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(
        nameof(Settings), typeof(TransformSettings), typeof(TransformEditor),
        new PropertyMetadata(null, (d, e) => ((TransformEditor)d).UpdateTargets(e.NewValue as TransformSettings)));

    public TransformSettings? Settings
    {
        get => (TransformSettings?)GetValue(SettingsProperty);
        set => SetValue(SettingsProperty, value);
    }

    public ItemProperty[]? ItemProperties { get; set; }
    public event EventHandler? BeginEdit;
    public event EventHandler? EndEdit;
    public TransformEditor() => InitializeComponent();

    public void SetEditorInfo(IEditorInfo? info)
    {
        skewEditor.SetEditorInfo(info);
        zoomEditor.SetEditorInfo(info);
    }

    private void UpdateTargets(TransformSettings? settings)
    {
        if (settings is null) { skewEditor.Target = null; zoomEditor.Target = null; return; }
        skewEditor.GroupExpansionScope = settings.UiKey + ":skew";
        zoomEditor.GroupExpansionScope = settings.UiKey + ":zoom";
        skewEditor.Target = settings.Skew;
        zoomEditor.Target = new ZoomSettings(settings.Zoom);
    }

    private void Editor_BeginEdit(object? sender, EventArgs e) => BeginEdit?.Invoke(this, e);
    private void Editor_EndEdit(object? sender, EventArgs e) => EndEdit?.Invoke(this, e);
}
