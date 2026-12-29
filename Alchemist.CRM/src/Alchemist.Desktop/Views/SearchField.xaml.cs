using System.Windows.Controls;

namespace Alchemist.Desktop.Views;

/// <summary>Поле быстрого поиска с очисткой по одному нажатию.</summary>
public partial class SearchField : UserControl
{
    /// <summary>Загружает компоненты представления.</summary>
    public SearchField() => InitializeComponent();

    private void ClearSearch(object sender, System.Windows.RoutedEventArgs e)
    {
        Input.Clear();
        Input.Focus();
    }
}
