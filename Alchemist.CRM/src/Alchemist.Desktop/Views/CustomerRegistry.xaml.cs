using System.Windows.Controls;

namespace Alchemist.Desktop.Views;

/// <summary>Таблица клиентов с поиском, фильтрами и сортируемыми заголовками.</summary>
public partial class CustomerRegistry : UserControl
{
    /// <summary>Загружает компоненты представления.</summary>
    public CustomerRegistry() => InitializeComponent();

    private Alchemist.Application.Models.CustomerQuery? lastQuery;

    private void OnItemsChanged(object sender, System.Windows.Data.DataTransferEventArgs e)
    {
        if (DataContext is ViewModels.CustomerListViewModel model && model.Query != lastQuery)
        {
            Scroller.ScrollToTop();
            lastQuery = model.Query;
        }
    }
}
