using Alchemist.Application.Models;
using Alchemist.Domain.Models;

namespace Alchemist.Application.Interfaces;

/// <summary>Порт хранения клиентов и визитов. Не зависит от формата базы.</summary>
public interface ICustomerStore
{
    /// <summary>Создаёт клиента с уникальным номером телефона.</summary>
    Task<long> InsertAsync(CustomerProfile profile, long registeredAt);

    /// <summary>Добавляет посещение только для существующего клиента.</summary>
    Task AddVisitAsync(long customerId, long visitedAt);

    /// <summary>Возвращает страницу реестра и показатели магазина за заданный период.</summary>
    Task<CustomerPage> ReadAsync(CustomerQuery query, VisitPeriod period, CancellationToken cancellationToken);
}
