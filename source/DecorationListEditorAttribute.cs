using System.Windows;
using System.Windows.Data;
using YukkuriMovieMaker.Commons;

namespace DecorationHub;

public sealed class DecorationListEditorAttribute : PropertyEditorAttribute2
{
    public DecorationListEditorAttribute() => PropertyEditorSize = PropertyEditorSize.FullWidth;

    public override FrameworkElement Create() => new DecorationListEditor();

    public override void SetBindings(FrameworkElement control, ItemProperty[] itemProperties)
    {
        if (control is not DecorationListEditor editor || itemProperties.Length == 0)
            return;

        editor.ItemProperties = itemProperties;
        var first = itemProperties[0];
        editor.SetBinding(DecorationListEditor.EntriesProperty,
            new Binding(first.PropertyInfo.Name) { Source = first.PropertyOwner, Mode = BindingMode.OneWay });
    }

    public override void ClearBindings(FrameworkElement control)
    {
        if (control is not DecorationListEditor editor)
            return;

        BindingOperations.ClearBinding(editor, DecorationListEditor.EntriesProperty);
        editor.ItemProperties = null;
    }
}
