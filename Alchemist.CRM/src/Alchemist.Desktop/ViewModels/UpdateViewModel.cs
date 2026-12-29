using System.IO;
using Alchemist.Desktop.Interfaces;
using Alchemist.Desktop.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Подтверждение перехода на новую версию и прогресс загрузки.</summary>
internal sealed partial class UpdateViewModel(IUpdateService updates, ReleaseInfo release)
    : DialogViewModel("Доступно обновление", "Обновить и перезапустить")
{
    private CancellationTokenSource? download;

    /// <summary>Номера текущей и новой сборок.</summary>
    public string Versions => $"{updates.Current}   →   {release.Version}";

    /// <summary>Размер файла для загрузки из GitHub Releases.</summary>
    public string Size => $"Загрузка с GitHub · {release.Size / 1048576.0:F1} МБ";

    /// <summary>Загруженная доля архива в процентах.</summary>
    [ObservableProperty]
    public partial int Percent { get; private set; }

    /// <summary>Прерывает скачивание до запуска установщика.</summary>
    protected override void CancelSaving() => download?.Cancel();

    /// <summary>Загружает архив с проверкой контрольной суммы и передаёт управление установщику.</summary>
    protected override async Task<string> SaveAsync()
    {
        Percent = 0;
        using var source = new CancellationTokenSource();
        download = source;
        try
        {
            await updates.PrepareAsync(release, new Progress<int>(p => Percent = p), source.Token);
            return "";
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            throw new InvalidOperationException("Загрузка отменена.");
        }
        finally
        {
            download = null;
        }
    }

    /// <summary>Показывает сообщение об обновлении отдельно от ошибок хранилища.</summary>
    protected override string DescribeError(Exception error) => error switch
    {
        InvalidOperationException or InvalidDataException => error.Message,
        UnauthorizedAccessException => "Нет доступа к папке приложения.",
        IOException => "Проверьте свободное место и доступ к папке приложения.",
        _ => "Не удалось загрузить обновление. Проверьте подключение и попробуйте снова."
    };
}
