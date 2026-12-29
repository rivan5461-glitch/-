using Alchemist.Desktop.Models;
using Alchemist.Domain.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Черновик фильтров. Изменения применяются только после подтверждения.</summary>
internal sealed partial class FilterViewModel : DialogViewModel
{
    private readonly CustomerListViewModel list;

    internal FilterViewModel(CustomerListViewModel list) : base("Фильтры", "Применить")
    {
        this.list = list;
        var query = list.Query;
        SelectedTag = Tags.Single(t => t.Value == query.Tag);
        MinTotal = query.MinTotal.ToString()!;
        MaxTotal = query.MaxTotal.ToString()!;
        MinMonth = query.MinMonth.ToString()!;
        MaxMonth = query.MaxMonth.ToString()!;
    }

    /// <summary>Варианты фильтра по статусу.</summary>
    public IReadOnlyList<TagOption> Tags { get; } =
        [new("Все", null), new("Новичок", CustomerTag.New), new("Активный", CustomerTag.Active), new("Постоянник", CustomerTag.Regular)];

    /// <summary>Выбранное значение тега.</summary>
    [ObservableProperty]
    public partial TagOption SelectedTag { get; set; }

    /// <summary>Нижняя граница общего количества визитов.</summary>
    [ObservableProperty]
    public partial string MinTotal { get; set; }

    /// <summary>Верхняя граница общего количества визитов.</summary>
    [ObservableProperty]
    public partial string MaxTotal { get; set; }

    /// <summary>Нижняя граница количества визитов за месяц.</summary>
    [ObservableProperty]
    public partial string MinMonth { get; set; }

    /// <summary>Верхняя граница количества визитов за месяц.</summary>
    [ObservableProperty]
    public partial string MaxMonth { get; set; }

    [RelayCommand]
    private void Reset()
    {
        SelectedTag = Tags[0];
        MinMonth = MaxMonth = MinTotal = MaxTotal = "";
    }

    /// <summary>Проверяет числовые диапазоны и переводит реестр на первую страницу.</summary>
    protected override async Task<string> SaveAsync()
    {
        var query = list.Query with
        {
            Tag = SelectedTag.Value,
            MinTotal = Parse(MinTotal),
            MaxTotal = Parse(MaxTotal),
            MinMonth = Parse(MinMonth),
            MaxMonth = Parse(MaxMonth)
        };
        if (query.MinMonth > query.MaxMonth || query.MinTotal > query.MaxTotal)
            throw new ArgumentException("Значение «от» не должно превышать значение «до».");
        await list.ApplyAsync(query);
        return "";
    }

    private static int? Parse(string value) => string.IsNullOrWhiteSpace(value) ? null :
        int.TryParse(value, out var number) && number >= 0 ? number :
        throw new ArgumentException("Введите целое неотрицательное число или оставьте поле пустым.");
}
