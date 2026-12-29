using Alchemist.Domain.Models;

namespace Alchemist.Desktop.Models;

/// <summary>Подпись и необязательный ключ категории.</summary>
internal sealed record TagOption(string Title, CustomerTag? Value);
