using Alchemist.Application.Interfaces;
using Alchemist.Desktop.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Подтверждение визита из строки или через поиск по всему реестру.</summary>
internal sealed partial class VisitViewModel : DialogViewModel, IDisposable
{
    private readonly ILoyaltyService service;

    internal VisitViewModel(ILoyaltyService service, CustomerItem? customer)
        : base("Отметить визит", "Отметить визит")
    {
        this.service = service;
        Selected = customer;
        IsPicker = customer is null;
        List = new(service, 5);
        List.ResultsChanging += ClearSelection;
        if (IsPicker)
            _ = List.RefreshAsync();
    }

    /// <summary>Список для выбора зарегистрированного клиента.</summary>
    public CustomerListViewModel List { get; }

    /// <summary>Показывать ли поиск вместо подтверждения конкретной строки.</summary>
    public bool IsPicker { get; }

    /// <summary>Клиент, которому сотрудник собирается добавить один визит.</summary>
    [ObservableProperty]
    public partial CustomerItem? Selected { get; set; }

    private void ClearSelection() => Selected = null;

    /// <summary>Сохраняет визит по идентификатору выбранной записи.</summary>
    protected override async Task<string> SaveAsync()
    {
        var customer = Selected ?? throw new ArgumentException("Выберите клиента из списка.");
        await service.VisitAsync(customer.Id);
        return $"Визит отмечен · {customer.FullName}";
    }

    /// <summary>Прерывает поиск клиента.</summary>
    public void Dispose() => List.Dispose();
}
