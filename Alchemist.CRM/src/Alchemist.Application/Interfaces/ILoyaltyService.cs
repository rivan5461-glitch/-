using Alchemist.Application.Models;

namespace Alchemist.Application.Interfaces;

/// <summary>Сценарии сотрудника. Интерфейс можно реализовать HTTP-клиентом или обернуть проверкой прав.</summary>
public interface ILoyaltyService
{
    /// <summary>Регистрирует клиента без автоматического добавления первого визита.</summary>
    Task<long> RegisterAsync(string fullName, string phone);

    /// <summary>Фиксирует один подтверждённый визит в текущий момент.</summary>
    Task VisitAsync(long customerId);

    /// <summary>Ищет клиентов и возвращает обновлённые счётчики.</summary>
    Task<CustomerPage> SearchAsync(CustomerQuery query, CancellationToken cancellationToken = default);
}
