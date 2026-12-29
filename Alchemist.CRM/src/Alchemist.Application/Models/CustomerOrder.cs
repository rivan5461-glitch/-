namespace Alchemist.Application.Models;

/// <summary>Допустимые ключи сортировки реестра клиентов.</summary>
public enum CustomerOrder
{
    /// <summary>Порядок регистрации клиентов.</summary>
    Registration,
    /// <summary>Фамилия, имя и отчество.</summary>
    FullName,
    /// <summary>Международный номер.</summary>
    Phone,
    /// <summary>Общее число визитов.</summary>
    Total,
    /// <summary>Посещения за скользящий месяц.</summary>
    Month,
    /// <summary>Момент последнего посещения.</summary>
    LastVisit,
    /// <summary>Достигнутая категория лояльности.</summary>
    Tag
}
