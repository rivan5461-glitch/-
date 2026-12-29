using Alchemist.Application.Interfaces;
using Alchemist.Application.Models;
using Alchemist.Desktop.Models;
using Alchemist.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Alchemist.Desktop.ViewModels;

/// <summary>Поиск, сортировка и пагинация для основной таблицы и выбора клиента.</summary>
internal sealed partial class CustomerListViewModel(ILoyaltyService service, int pageSize) : ObservableObject, IDisposable
{
    private CancellationTokenSource? pending;
    private CustomerQuery query = new(PageSize: pageSize);
    private bool disposed;

    /// <summary>Текущий запрос без изменений из ещё не применённого диалога.</summary>
    public CustomerQuery Query
    {
        get => query;
        private set => SetProperty(ref query, value);
    }

    /// <summary>Поисковая строка по ФИО или телефону.</summary>
    [ObservableProperty]
    public partial string Search { get; set; } = "";

    /// <summary>Данные текущей страницы.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(Range))]
    public partial IReadOnlyList<CustomerItem> Items { get; private set; } = [];

    /// <summary>Показатели всего магазина.</summary>
    [ObservableProperty]
    public partial StoreTotals Totals { get; private set; } = new(0, 0, 0);

    /// <summary>Номер и общее количество страниц в результате.</summary>
    [ObservableProperty]
    public partial string PageLabel { get; private set; } = "1 из 1";

    /// <summary>Доступность перехода назад.</summary>
    [ObservableProperty]
    public partial bool HasPrevious { get; private set; }

    /// <summary>Доступность перехода вперёд.</summary>
    [ObservableProperty]
    public partial bool HasNext { get; private set; }

    /// <summary>Число совпадений по всем страницам.</summary>
    [ObservableProperty]
    public partial int Matches { get; private set; }

    /// <summary>Сообщение при недоступности файла.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(CanSelect))]
    public partial string? Error { get; private set; }

    /// <summary>Признак загрузки актуального запроса.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(CanSelect))]
    public partial bool Loading { get; private set; }

    /// <summary>Выбор разрешён только из актуальной выдачи.</summary>
    public bool CanSelect => !Loading && Error is null;

    /// <summary>Показывать ли подсказку пустого списка.</summary>
    public bool IsEmpty => !Loading && Error is null && Items.Count == 0;

    /// <summary>Диапазон строк текущей страницы.</summary>
    public string Range => Matches == 0 ? "0 из 0" :
        $"{(Query.Page - 1) * pageSize + 1}–{(Query.Page - 1) * pageSize + Items.Count} из {Matches}";

    /// <summary>Есть ли активные фильтры по тегу или количеству.</summary>
    public bool IsFiltered => Query.Tag.HasValue || Query.MinTotal.HasValue || Query.MaxTotal.HasValue ||
                              Query.MinMonth.HasValue || Query.MaxMonth.HasValue;

    internal event Action? ResultsChanging;

    partial void OnSearchChanged(string value) =>
        _ = LoadAsync(Query with { Search = value, Page = 1 }, debounce: true);

    internal Task ApplyAsync(CustomerQuery filters) =>
        LoadAsync(filters with { Page = 1 });

    [RelayCommand]
    internal Task RefreshAsync() => LoadAsync(Query);

    [RelayCommand]
    internal Task ResetAsync()
    {
        Search = "";
        return LoadAsync(new(PageSize: pageSize));
    }

    [RelayCommand]
    private Task PreviousAsync() => HasPrevious ? LoadAsync(Query with { Page = Query.Page - 1 }) : Task.CompletedTask;

    [RelayCommand]
    private Task NextAsync() => HasNext ? LoadAsync(Query with { Page = Query.Page + 1 }) : Task.CompletedTask;

    [RelayCommand]
    private Task SortAsync(CustomerOrder order) => LoadAsync(Query with
    {
        Page = 1,
        Order = order,
        Descending = order == Query.Order ? !Query.Descending : order is not (CustomerOrder.FullName or CustomerOrder.Phone)
    });

    private async Task LoadAsync(CustomerQuery request, bool debounce = false)
    {
        if (disposed)
            return;

        pending?.Cancel();
        using var source = new CancellationTokenSource();
        pending = source;
        Query = request;
        OnPropertyChanged(nameof(IsFiltered));
        Loading = true;
        Error = null;
        ResultsChanging?.Invoke();
        try
        {
            if (debounce)
                await Task.Delay(220, source.Token);

            var result = await service.SearchAsync(request, source.Token);
            source.Token.ThrowIfCancellationRequested();
            Query = request with { Page = result.Page };
            Totals = result.Totals;
            Matches = result.Matches;
            Items = result.Items.Select(r => new CustomerItem(r)).ToList();
            HasPrevious = result.Page > 1;
            HasNext = result.Page < result.PageCount;
            PageLabel = $"{result.Page} из {result.PageCount}";
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!source.IsCancellationRequested)
            {
                Matches = 0;
                Items = [];
                HasNext = HasPrevious = false;
                PageLabel = "—";
                Error = ErrorText.For(ex);
            }
        }
        finally
        {
            if (pending == source)
            {
                pending = null;
                Loading = false;
            }
        }
    }

    /// <summary>Останавливает незавершённый поиск при закрытии окна.</summary>
    public void Dispose()
    {
        disposed = true;
        pending?.Cancel();
    }
}
