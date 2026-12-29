using System.ComponentModel;
using System.Windows.Threading;
using System.Windows;
using Alchemist.Desktop.ViewModels;

namespace Alchemist.Desktop.Views;

/// <summary>Главное окно с системными командами и обновлением при смене времени.</summary>
public partial class MainWindow : Window
{
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMinutes(1) };

    /// <summary>Учитывает рабочую область дисплея и запускает обновление счётчиков.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        refresh.Tick += Refresh;
        refresh.Start();
    }

    private async void Refresh(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel { Dialog: null, Registry.Loading: false } model)
            await model.Registry.RefreshAsync();
    }

    private void Minimize(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximize(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(this);
        else
            SystemCommands.MaximizeWindow(this);
    }

    private void Exit(object sender, RoutedEventArgs e) => Close();

    /// <summary>Не прерывает запись в процессе подтверждения операции.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (DataContext is MainViewModel { Dialog.Saving: true })
            e.Cancel = true;
        base.OnClosing(e);
    }

    /// <summary>Останавливает фоновое обновление при закрытии.</summary>
    protected override void OnClosed(EventArgs e)
    {
        refresh.Stop();
        (DataContext as IDisposable)?.Dispose();
        base.OnClosed(e);
    }
}
