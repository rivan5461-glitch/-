namespace Alchemist.Domain.Models;

/// <summary>Проверенные регистрационные данные клиента с телефоном в международном формате.</summary>
public sealed record CustomerProfile
{
    private CustomerProfile(string fullName, string phone)
    {
        FullName = fullName;
        Phone = phone;
    }

    /// <summary>Фамилия, имя и отчество, если есть.</summary>
    public string FullName { get; }

    /// <summary>Номер со знаком плюс и кодом страны, без разделителей.</summary>
    public string Phone { get; }

    /// <summary>Проверяет данные и приводит варианты записи одного номера к общему ключу.</summary>
    public static CustomerProfile Create(string fullName, string phone)
    {
        var name = NormalizeSpaces(fullName);
        if (name.Length is < 2 or > 120 || !name.Any(char.IsLetter) ||
            name.Any(c => !char.IsLetter(c) && !" -'’.".Contains(c)))
            throw new ArgumentException("Укажите ФИО буквами, от 2 до 120 символов.");

        var input = phone.Trim();
        var digits = PhoneDigits(input);
        if (input.Length == 0 || input.TrimStart('+').Any(c => !char.IsAsciiDigit(c) && !" ()-".Contains(c))
            || input.StartsWith("++", StringComparison.Ordinal))
            throw InvalidPhone();

        if (!input.StartsWith('+'))
        {
            digits = digits switch
            {
                { Length: 10 } => "7" + digits,
                { Length: 11 } when digits[0] is '7' or '8' => "7" + digits[1..],
                _ => throw InvalidPhone()
            };
        }

        if (digits.Length is < 8 or > 15 || digits[0] == '0' || (digits[0] == '7' && digits.Length != 11))
            throw InvalidPhone();

        return new CustomerProfile(name, "+" + digits);
    }

    /// <summary>Убирает лишние пробелы, в том числе при вставке текста из буфера.</summary>
    public static string NormalizeSpaces(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Выделяет цифры номера для регистрации и поиска.</summary>
    public static string PhoneDigits(string value) => new(value.Where(char.IsAsciiDigit).ToArray());

    private static ArgumentException InvalidPhone() =>
        new("Введите номер в формате +7 (999) 123-45-67 или с международным кодом страны.");
}
