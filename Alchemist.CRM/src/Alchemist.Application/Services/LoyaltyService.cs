using Alchemist.Application.Interfaces;
using Alchemist.Application.Models;
using Alchemist.Domain.Models;

namespace Alchemist.Application.Services;

/// <summary>Проверяет команды сотрудника и задаёт единое время для каждого запроса.</summary>
public sealed class LoyaltyService(ICustomerStore store, TimeProvider clock) : ILoyaltyService
{
    /// <summary>Проверяет имя и номер перед регистрацией.</summary>
    public Task<long> RegisterAsync(string fullName, string phone) =>
        store.InsertAsync(CustomerProfile.Create(fullName, phone), clock.GetUtcNow().ToUnixTimeMilliseconds());

    /// <summary>Записывает посещение по идентификатору выбранного клиента.</summary>
    public Task VisitAsync(long customerId) =>
        store.AddVisitAsync(customerId, clock.GetUtcNow().ToUnixTimeMilliseconds());

    /// <summary>Проверяет параметры и запрашивает данные за текущий период.</summary>
    public Task<CustomerPage> SearchAsync(CustomerQuery query, CancellationToken cancellationToken = default)
    {
        query.Validate();
        return store.ReadAsync(query, VisitPeriod.From(clock), cancellationToken);
    }
}
