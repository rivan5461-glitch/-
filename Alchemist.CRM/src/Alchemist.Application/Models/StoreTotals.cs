namespace Alchemist.Application.Models;

/// <summary>Показатели всего магазина, независимо от фильтров и страницы.</summary>
public sealed record StoreTotals(int Customers, int VisitsToday, int Regulars);
