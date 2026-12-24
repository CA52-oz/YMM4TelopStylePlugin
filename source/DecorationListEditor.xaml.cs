using System.Collections.Immutable;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json;
using YukkuriMovieMaker.Commons;

namespace DecorationHub;

public partial class DecorationListEditor : UserControl, IPropertyEditorControl2
{
    private IEditorInfo? editorInfo;

    public event EventHandler? BeginEdit;
    public event EventHandler? EndEdit;
    public ItemProperty[]? ItemProperties { get; set; }

    public ImmutableList<DecorationEntry> Entries
    {
        get => (ImmutableList<DecorationEntry>)GetValue(EntriesProperty);
        set => SetValue(EntriesProperty, value);
    }

    public static readonly DependencyProperty EntriesProperty = DependencyProperty.Register(
        nameof(Entries), typeof(ImmutableList<DecorationEntry>), typeof(DecorationListEditor),
        new PropertyMetadata(ImmutableList<DecorationEntry>.Empty));

    public DecorationListEditor()
    {
        InitializeComponent();
        Loaded += (_, _) => Dispatcher.BeginInvoke(ApplyEditorInfo, DispatcherPriority.Loaded);
    }

    public void SetEditorInfo(IEditorInfo? info)
    {
        editorInfo = info;
        ApplyEditorInfo();
    }

    private void Root_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // 模様の一覧など、内側でスクロールできる領域を優先する。
        for (var child = e.OriginalSource as DependencyObject; child is not null && child != this; child = GetParent(child))
        {
            if (child is not ScrollViewer inner || inner.ScrollableHeight <= 0)
                continue;
            var offset = Math.Clamp(inner.VerticalOffset - e.Delta / 3.0, 0, inner.ScrollableHeight);
            inner.ScrollToVerticalOffset(offset);
            e.Handled = true;
            return;
        }

        for (DependencyObject? parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is not ScrollViewer scroll || scroll.ScrollableHeight <= 0)
                continue;
            var next = Math.Clamp(scroll.VerticalOffset - e.Delta / 3.0, 0, scroll.ScrollableHeight);
            if (Math.Abs(next - scroll.VerticalOffset) < 0.1)
                continue;
            scroll.ScrollToVerticalOffset(next);
            e.Handled = true;
            return;
        }
    }

    private static DependencyObject? GetParent(DependencyObject element)
        => element is Visual or System.Windows.Media.Media3D.Visual3D
            ? VisualTreeHelper.GetParent(element)
            : LogicalTreeHelper.GetParent(element);

    private void ApplyEditorInfo()
    {
        if (editorInfo is null)
            return;
        Visit(this, element =>
        {
            if (element is DecorationEntryCard card)
                card.SetEditorInfo(editorInfo);
        });
    }

    private static void Visit(DependencyObject parent, Action<DependencyObject> action)
    {
        action(parent);
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            Visit(VisualTreeHelper.GetChild(parent, i), action);
    }

    private void EditAll(Func<ImmutableList<DecorationEntry>, ImmutableList<DecorationEntry>> edit)
    {
        if (ItemProperties is null)
            return;
        BeginEdit?.Invoke(this, EventArgs.Empty);
        foreach (var property in ItemProperties)
        {
            var entries = property.GetValue<ImmutableList<DecorationEntry>>();
            if (entries is not null)
                property.SetValue(edit(entries));
        }
        EndEdit?.Invoke(this, EventArgs.Empty);
        ApplyEditorInfo();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
        => EditAll(entries => entries.Add(new DecorationEntry()));

    private void EntryCard_ActionRequested(object? sender, DecorationEntryActionEventArgs e)
    {
        var index = Entries.IndexOf(e.Entry);
        if (index < 0)
            return;

        switch (e.Action)
        {
            case DecorationEntryAction.MoveUp when index > 0:
                EditAll(entries => Move(entries, index, index - 1));
                break;
            case DecorationEntryAction.MoveDown when index < Entries.Count - 1:
                EditAll(entries => Move(entries, index, index + 1));
                break;
            case DecorationEntryAction.Duplicate:
                EditAll(entries => entries.Insert(Math.Min(index + 1, entries.Count), Clone(e.Entry)));
                break;
            case DecorationEntryAction.Delete:
                EditAll(entries => index < entries.Count ? entries.RemoveAt(index) : entries);
                break;
        }
    }

    private static ImmutableList<DecorationEntry> Move(ImmutableList<DecorationEntry> entries, int from, int to)
    {
        if (from < 0 || from >= entries.Count || to < 0 || to >= entries.Count)
            return entries;
        var builder = entries.ToBuilder();
        var entry = builder[from];
        builder.RemoveAt(from);
        builder.Insert(to, entry);
        return builder.ToImmutable();
    }

    private static DecorationEntry Clone(DecorationEntry entry)
    {
        var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
        var json = JsonConvert.SerializeObject(entry, settings);
        return JsonConvert.DeserializeObject<DecorationEntry>(json, settings) ?? new DecorationEntry(entry.Type);
    }

    private void EntryCard_BeginEdit(object? sender, EventArgs e) => BeginEdit?.Invoke(this, e);
    private void EntryCard_EndEdit(object? sender, EventArgs e) => EndEdit?.Invoke(this, e);
}
