using System.Diagnostics;
using Alchemist.Application.Exceptions;

namespace Alchemist.Desktop.Services;

internal static class ErrorText
{
    internal static string For(Exception exception)
    {
        if (exception is CustomerException or ArgumentException)
            return exception.Message;

        Debug.WriteLine(exception);
        return "Не удалось обратиться к базе. Проверьте доступ к папке приложения и повторите попытку.";
    }
}
