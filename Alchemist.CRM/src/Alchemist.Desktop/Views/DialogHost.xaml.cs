using System.Windows.Controls;
using System.Windows.Media;

namespace Alchemist.Desktop.Views;

/// <summary>Модальный контейнер с кнопками подтверждения и отмены.</summary>
public partial class DialogHost : UserControl
{
    /// <summary>Загружает компоненты представления.</summary>
    public DialogHost() => InitializeComponent();

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        Dispatcher.InvokeAsync(() =>
        {
            var first = FindField(this);
            if (first != null)
                first.Focus();
            else
                MoveFocus(new(System.Windows.Input.FocusNavigationDirection.First));
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private static TextBox? FindField(System.Windows.DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is TextBox { IsVisible: true } input)
                return input;
            if (FindField(child) is { } field)
                return field;
        }
        return null;
    }
}
