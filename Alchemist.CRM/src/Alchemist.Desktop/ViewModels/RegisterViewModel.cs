using Alchemist.Application.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Форма создания карточки клиента.</summary>
internal sealed partial class RegisterViewModel(ILoyaltyService service)
    : DialogViewModel("Новый клиент", "Зарегистрировать")
{
    /// <summary>Введённые сотрудником ФИО.</summary>
    [ObservableProperty]
    public partial string FullName { get; set; } = "";

    /// <summary>Введённый номер телефона.</summary>
    [ObservableProperty]
    public partial string Phone { get; set; } = "";

    /// <summary>Сохраняет нового клиента без первого визита.</summary>
    protected override async Task<string> SaveAsync()
    {
        await service.RegisterAsync(FullName, Phone);
        return "Клиент зарегистрирован";
    }
}
