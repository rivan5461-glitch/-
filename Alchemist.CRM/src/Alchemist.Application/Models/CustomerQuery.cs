using Alchemist.Domain.Models;

namespace Alchemist.Application.Models;

/// <summary>Страница, фильтры и порядок вывода реестра, общие для настольного клиента и будущего API.</summary>
public sealed record CustomerQuery(
    string Search = "",
    CustomerTag? Tag = null,
    int? MinTotal = null,
    int? MaxTotal = null,
    int? MinMonth = null,
    int? MaxMonth = null,
    CustomerOrder Order = CustomerOrder.Registration,
    bool Descending = true,
    int Page = 1,
    int PageSize = 10)
{
    internal void Validate()
    {
        if (Page < 1 || PageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(Page));
        if (MinTotal < 0 || MaxTotal < 0 || MinMonth < 0 || MaxMonth < 0 ||
            MinTotal > MaxTotal || MinMonth > MaxMonth)
            throw new ArgumentException("Проверьте границы количества визитов.");
    }
}
