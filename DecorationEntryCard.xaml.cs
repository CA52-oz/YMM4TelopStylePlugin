using System.Windows;
using System.Windows.Controls;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Plugin.Community.Effect.Video.InnerOutline;

namespace DecorationHub;

public enum DecorationEntryAction { MoveUp, MoveDown, Duplicate, Delete }

public sealed class DecorationEntryActionEventArgs(DecorationEntry entry, DecorationEntryAction action) : EventArgs
{
    public DecorationEntry Entry { get; } = entry;
    public DecorationEntryAction Action { get; } = action;
}

public partial class DecorationEntryCard : UserControl
{
    private bool updatingType;
    private DecorationEntry? subscribedEntry;
    private OutlineSettings? outlineSettings;

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(DecorationEntry), typeof(DecorationEntryCard),
        new PropertyMetadata(null, (d, e) => ((DecorationEntryCard)d).UpdateEntry(e.NewValue as DecorationEntry)));

    public DecorationEntry? Entry
    {
        get => (DecorationEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    public event EventHandler<DecorationEntryActionEventArgs>? ActionRequested;
    public event EventHandler? BeginEdit;
    public event EventHandler? EndEdit;

    public DecorationEntryCard()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateEntry(Entry);
        Unloaded += (_, _) =>
        {
            outlineSettings?.Dispose();
            outlineSettings = null;
            if (subscribedEntry is not null)
                subscribedEntry.PropertyChanged -= Entry_PropertyChanged;
            subscribedEntry = null;
        };
    }

    public void SetEditorInfo(YukkuriMovieMaker.Commons.IEditorInfo? info)
    {
        outlineEditor.SetEditorInfo(info);
        shadowEditor.SetEditorInfo(info);
        patternEditor.SetEditorInfo(info);
        innerOutlineEditor.SetEditorInfo(info);
        propertiesEditor.SetEditorInfo(info);
    }

    private void UpdateEntry(DecorationEntry? entry)
    {
        if (!ReferenceEquals(subscribedEntry, entry))
        {
            if (subscribedEntry is not null)
                subscribedEntry.PropertyChanged -= Entry_PropertyChanged;
            subscribedEntry = entry;
            if (subscribedEntry is not null)
                subscribedEntry.PropertyChanged += Entry_PropertyChanged;
        }

        updatingType = true;
        typeCombo.SelectedValue = entry?.Type;
        var scope = entry?.UiKey ?? "empty";
        outlineEditor.GroupExpansionScope = scope + ":outline";
        shadowEditor.GroupExpansionScope = scope + ":shadow";
        patternEditor.GroupExpansionScope = scope + ":pattern";
        innerOutlineEditor.GroupExpansionScope = scope + ":innerOutline";
        propertiesEditor.GroupExpansionScope = scope + ":additional:" + entry?.Type;
        outlineSettings?.Dispose();
        outlineSettings = null;
        var hasOutline = entry?.Type is DecorationType.Outline or DecorationType.OutlineAndShadow;
        var hasShadow = entry?.Type is DecorationType.Shadow or DecorationType.OutlineAndShadow;
        var isInnerOutline = entry?.Type == DecorationType.InnerOutline;
        var isAdditional = entry is not null && DecorationCatalog.IsAdditional(entry.Type) && !isInnerOutline;
        outlineSection.Visibility = hasOutline ? Visibility.Visible : Visibility.Collapsed;
        shadowSection.Visibility = hasShadow ? Visibility.Visible : Visibility.Collapsed;
        patternSection.Visibility = hasOutline || hasShadow ? Visibility.Visible : Visibility.Collapsed;
        propertiesEditor.Visibility = isAdditional ? Visibility.Visible : Visibility.Collapsed;
        innerOutlineEditor.Visibility = isInnerOutline ? Visibility.Visible : Visibility.Collapsed;
        if (entry is not null)
        {
            entry.SyncSharedBrush();
            if (hasOutline) outlineEditor.Target = outlineSettings = new OutlineSettings(entry.Outline);
            if (hasShadow) shadowEditor.Target = new ShadowSettings(entry.Shadow);
            if (hasOutline || hasShadow)
            {
                patternEditor.Target = new PatternSettings(hasOutline ? entry.Outline.StrokeBrush : entry.Shadow.Brush);
            }
            if (isInnerOutline) innerOutlineEditor.Target = new InnerOutlineSettings((InnerOutlineEffect)entry.Effect);
            if (isAdditional) propertiesEditor.Target = entry.Effect;
        }
        updatingType = false;
    }

    private void Entry_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DecorationEntry.Type) || e.PropertyName == nameof(DecorationEntry.Effect))
            UpdateEntry(sender as DecorationEntry);
    }

    private void TypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updatingType && Entry is not null && typeCombo.SelectedValue is DecorationType type)
            Entry.Type = type;
    }

    private void Request(DecorationEntryAction action)
    {
        if (Entry is not null)
            ActionRequested?.Invoke(this, new DecorationEntryActionEventArgs(Entry, action));
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e) => Request(DecorationEntryAction.MoveUp);
    private void MoveDown_Click(object sender, RoutedEventArgs e) => Request(DecorationEntryAction.MoveDown);
    private void Duplicate_Click(object sender, RoutedEventArgs e) => Request(DecorationEntryAction.Duplicate);
    private void Delete_Click(object sender, RoutedEventArgs e) => Request(DecorationEntryAction.Delete);
    private void PropertiesEditor_BeginEdit(object? sender, EventArgs e) => BeginEdit?.Invoke(this, e);
    private void PropertiesEditor_EndEdit(object? sender, EventArgs e) => EndEdit?.Invoke(this, e);
}
