using Alchemist.Domain.Models;

namespace Alchemist.Domain.Rules;

/// <summary>Правила присвоения тегов по фактически зарегистрированным визитам.</summary>
public static class Loyalty
{
    /// <summary>Минимум посещений за последний месяц для постоянного клиента.</summary>
    public const int RegularThreshold = 10;

    /// <summary>Минимум посещений за последний месяц для активного клиента.</summary>
    public const int ActiveThreshold = 5;

    /// <summary>Вычисляет тег заново при каждом просмотре счётчиков.</summary>
    public static CustomerTag? Tag(int total, int month) => month switch
    {
        >= RegularThreshold => CustomerTag.Regular,
        >= ActiveThreshold => CustomerTag.Active,
        _ when total <= 1 => CustomerTag.New,
        _ => null
    };
}
