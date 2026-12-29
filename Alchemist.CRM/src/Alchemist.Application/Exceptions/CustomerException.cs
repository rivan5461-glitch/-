namespace Alchemist.Application.Exceptions;

/// <summary>Ожидаемая ошибка регистрации или выбора клиента с сообщением для сотрудника.</summary>
public sealed class CustomerException(string message) : Exception(message);
