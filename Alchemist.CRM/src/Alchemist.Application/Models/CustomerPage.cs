namespace Alchemist.Application.Models;

/// <summary>Результаты поиска и общие показатели для одного снимка базы данных.</summary>
public sealed record CustomerPage(IReadOnlyList<CustomerRow> Items, int Matches, int Page, int PageCount, StoreTotals Totals);
