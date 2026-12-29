using Alchemist.Domain.Models;
using Alchemist.Domain.Rules;

namespace Alchemist.Application.Models;

/// <summary>Строка реестра с итогами на момент запроса.</summary>
public sealed record CustomerRow(long Id, string FullName, string Phone, int Total, int Month, DateTimeOffset? LastVisit)
{
    /// <summary>Текущий тег клиента, если применимо.</summary>
    public CustomerTag? Tag => Loyalty.Tag(Total, Month);
}
