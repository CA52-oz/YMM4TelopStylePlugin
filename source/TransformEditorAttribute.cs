using System.Windows;
using System.Windows.Data;
using YukkuriMovieMaker.Commons;

namespace DecorationHub;

public sealed class TransformEditorAttribute : PropertyEditorAttribute2
{
    public TransformEditorAttribute() => PropertyEditorSize = PropertyEditorSize.FullWidth;
    public override FrameworkElement Create() => new TransformEditor();

    public override void SetBindings(FrameworkElement control, ItemProperty[] itemProperties)
    {
        if (control is not TransformEditor editor || itemProperties.Length == 0) return;
        var first = itemProperties[0];
        editor.SetBinding(TransformEditor.SettingsProperty,
            new Binding(first.PropertyInfo.Name) { Source = first.PropertyOwner, Mode = BindingMode.OneWay });
    }

    public override void ClearBindings(FrameworkElement control)
    {
        if (control is TransformEditor editor) BindingOperations.ClearBinding(editor, TransformEditor.SettingsProperty);
    }
}
