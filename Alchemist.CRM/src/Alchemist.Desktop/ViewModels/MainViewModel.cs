using System.Diagnostics;
using Alchemist.Application.Interfaces;
using Alchemist.Desktop.Interfaces;
using Alchemist.Desktop.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Связывает реестр, диалоги сотрудника и уведомления.</summary>
internal sealed partial class MainViewModel(ILoyaltyService service, IUpdateService updates) : ObservableObject, IDisposable
{
    private int notificationId;
    private readonly CancellationTokenSource lifetime = new();

    internal event Action? InstallerStarted;

    /// <summary>Основной список клиентов.</summary>
    public CustomerListViewModel Registry { get; } = new(service, 10);

    /// <summary>Доступный релиз, если текущая сборка устарела.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionLabel))]
    public partial ReleaseInfo? Available { get; private set; }

    /// <summary>Выполняется запрос к GitHub Releases.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionLabel))]
    public partial bool Checking { get; private set; }

    /// <summary>Подпись кнопки ручной проверки или перехода к обновлению.</summary>
    public string VersionLabel => Checking ? "Проверяем…" :
        Available is null ? $"v{updates.Current}" : $"Обновить до {Available.Version}";

    /// <summary>Открытый диалог, если есть.</summary>
    [ObservableProperty]
    public partial DialogViewModel? Dialog { get; private set; }

    /// <summary>Краткое подтверждение выполненного действия.</summary>
    [ObservableProperty]
    public partial string? Notification { get; private set; }

    [RelayCommand]
    private void Register() => Open(new RegisterViewModel(service));

    [RelayCommand]
    private void Visit(CustomerItem? customer) => Open(new VisitViewModel(service, customer));

    [RelayCommand]
    private void Filter() => Open(new FilterViewModel(Registry));

    [RelayCommand]
    private void CloseDialog() => Dialog?.Cancel();

    [RelayCommand]
    private Task CheckUpdatesAsync() => CheckAsync(manual: true);

    internal async Task CheckAsync(bool manual = false)
    {
        if (Checking || Dialog != null)
            return;
        Checking = true;
        try
        {
            Available = await updates.CheckAsync(lifetime.Token);
            if (Dialog != null || lifetime.IsCancellationRequested)
                return;
            if (Available != null)
                Open(new UpdateViewModel(updates, Available));
            else if (manual)
                _ = ShowNotificationAsync("Новых версий нет");
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (manual && !lifetime.IsCancellationRequested)
                _ = ShowNotificationAsync("Не удалось проверить обновления на GitHub");
        }
        finally
        {
            Checking = false;
        }
    }

    private void Open(DialogViewModel dialog)
    {
        Notification = null;
        Dialog = dialog;
        dialog.Closed += OnDialogClosed;
    }

    private void OnDialogClosed(string? message)
    {
        if (Dialog is UpdateViewModel && message != null)
        {
            InstallerStarted?.Invoke();
            return;
        }
        var registered = Dialog is RegisterViewModel;
        if (Dialog is IDisposable disposable)
            disposable.Dispose();
        Dialog = null;
        if (!string.IsNullOrEmpty(message))
        {
            _ = ShowNotificationAsync(message);
            _ = registered ? Registry.ResetAsync() : Registry.RefreshAsync();
        }
    }

    private async Task ShowNotificationAsync(string message)
    {
        int current = ++notificationId;
        Notification = message;
        await Task.Delay(TimeSpan.FromSeconds(3));
        if (current == notificationId)
            Notification = null;
    }

    /// <summary>Завершает поиск при выходе из программы.</summary>
    public void Dispose()
    {
        lifetime.Cancel();
        lifetime.Dispose();
        Registry.Dispose();
        (Dialog as IDisposable)?.Dispose();
    }
}
