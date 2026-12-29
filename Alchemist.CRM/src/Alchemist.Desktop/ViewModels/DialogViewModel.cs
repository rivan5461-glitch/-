using Alchemist.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Жизненный цикл модального действия с защитой от повторной отправки.</summary>
internal abstract partial class DialogViewModel(string title, string submitLabel) : ObservableObject
{
    /// <summary>Заголовок окна.</summary>
    public string Title => title;

    /// <summary>Подпись основной команды.</summary>
    public string SubmitLabel => submitLabel;

    /// <summary>Ошибка валидации или записи.</summary>
    [ObservableProperty]
    public partial string? Error { get; private set; }

    /// <summary>Выполняется операция сохранения.</summary>
    [ObservableProperty]
    public partial bool Saving { get; private set; }

    internal event Action<string?>? Closed;

    [RelayCommand]
    internal void Cancel()
    {
        if (Saving)
            CancelSaving();
        else
            Closed?.Invoke(null);
    }

    /// <summary>Отменяет только операции, допускающие безопасное прерывание.</summary>
    protected virtual void CancelSaving() { }

    /// <summary>Формирует сообщение для конкретного диалога.</summary>
    protected virtual string DescribeError(Exception error) => ErrorText.For(error);

    [RelayCommand]
    private async Task SubmitAsync()
    {
        if (Saving)
            return;
        Saving = true;
        Error = null;
        string message;
        try
        {
            message = await SaveAsync();
        }
        catch (Exception ex)
        {
            Error = DescribeError(ex);
            return;
        }
        finally
        {
            Saving = false;
        }

        Closed?.Invoke(message);
    }

    /// <summary>Проверяет поля и возвращает текст уведомления после выполнения операции.</summary>
    protected abstract Task<string> SaveAsync();
}
