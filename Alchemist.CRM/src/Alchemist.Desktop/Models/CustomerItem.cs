using System.Globalization;
using Alchemist.Application.Models;
using Alchemist.Domain.Models;

namespace Alchemist.Desktop.Models;

/// <summary>Представление строки реестра в локальном времени и привычном формате номера.</summary>
internal sealed class CustomerItem(CustomerRow row)
{
    internal long Id => row.Id;

    /// <summary>Имя клиента для таблицы и подтверждения визита.</summary>
    public string FullName => row.FullName;

    /// <summary>Номер с разделителями для быстрого чтения.</summary>
    public string Phone => row.Phone is { Length: 12 } p && p.StartsWith("+7", StringComparison.Ordinal)
        ? $"+7 ({p[2..5]}) {p[5..8]}-{p[8..10]}-{p[10..]}"
        : row.Phone;

    /// <summary>Инициалы для аватара в таблице.</summary>
    public string Initials => string.Concat(FullName.Split(' ').Take(2).Select(w => char.ToUpperInvariant(w[0])));

    /// <summary>Номер устойчивого цветового варианта аватара.</summary>
    public int ColorIndex => (int)(Id % 4);

    /// <summary>Всего визитов.</summary>
    public int Total => row.Total;

    /// <summary>Визиты за последний месяц.</summary>
    public int Month => row.Month;

    /// <summary>Вычисленный тег.</summary>
    public CustomerTag? Tag => row.Tag;

    /// <summary>Краткая отметка времени последнего посещения.</summary>
    public string LastVisit
    {
        get
        {
            if (row.LastVisit is not { } visit)
                return "—";
            var local = visit.LocalDateTime;
            return (DateTime.Today - local.Date).Days switch
            {
                0 => $"Сегодня, {local:HH:mm}",
                1 => $"Вчера, {local:HH:mm}",
                _ => local.ToString("dd.MM.yyyy, HH:mm", CultureInfo.InvariantCulture)
            };
        }
    }
}
