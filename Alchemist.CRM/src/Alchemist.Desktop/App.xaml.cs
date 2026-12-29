using System.IO;
using System.Windows;
using Alchemist.Application.Services;
using Alchemist.Desktop.Services;
using Alchemist.Desktop.ViewModels;
using Alchemist.Desktop.Views;
using Alchemist.Sqlite.Repositories;

namespace Alchemist.Desktop;

/// <summary>Создаёт зависимости настольного приложения и открывает локальную базу рядом с EXE.</summary>
public partial class App : System.Windows.Application
{
    private FileStream? lease;

    /// <summary>Подготавливает хранилище перед первым запросом к реестру.</summary>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is [UpdateInstaller.InstallArgument, var parent] && int.TryParse(parent, out var parentId))
        {
            await InstallAsync(parentId);
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, UpdateInstaller.Database);
        var store = new SqliteCustomerStore(path);
        try
        {
            lease = UpdateInstaller.OpenLease(AppContext.BaseDirectory);
            await store.InitializeAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show($"{ErrorText.For(exception)}\n\n{path}", "Алхимик · База недоступна",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var model = new MainViewModel(new LoyaltyService(store, TimeProvider.System), new GitHubUpdateService());
        MainWindow = new MainWindow { DataContext = model };
        model.InstallerStarted += MainWindow.Close;
        MainWindow.Show();
        if (e.Args is [UpdateInstaller.CleanupArgument, var stage, var process] && int.TryParse(process, out var installerId))
            _ = Task.Run(() => UpdateInstaller.TryCleanStage(stage, installerId));

        await model.Registry.RefreshAsync();
        if (lease != null)
            await model.CheckAsync();
    }

    private async Task InstallAsync(int parentId)
    {
        try
        {
            await Task.Run(() => UpdateInstaller.Install(parentId));
            Shutdown();
        }
        catch (Exception error)
        {
            MessageBox.Show("Не удалось завершить обновление. Закройте остальные окна программы и " +
                "проверьте права на папку. Рабочая база осталась на месте.\n\n" + error.Message,
                "Алхимик · Обновление", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <summary>Освобождает папку приложения перед заменой файлов.</summary>
    protected override void OnExit(ExitEventArgs e)
    {
        lease?.Dispose();
        lease = null;
        base.OnExit(e);
    }
}
