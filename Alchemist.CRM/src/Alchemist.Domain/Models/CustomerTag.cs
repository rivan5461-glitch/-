namespace Alchemist.Domain.Models;

/// <summary>Категория клиента в программе лояльности.</summary>
public enum CustomerTag
{
    /// <summary>Не более одного визита за всё время.</summary>
    New,
    /// <summary>От пяти до девяти визитов за месяц.</summary>
    Active,
    /// <summary>От десяти визитов за месяц.</summary>
    Regular
}
