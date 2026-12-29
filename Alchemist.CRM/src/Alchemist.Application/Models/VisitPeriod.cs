namespace Alchemist.Application.Models;

/// <summary>Границы отчёта включительно, сохранённые как Unix-время в миллисекундах.</summary>
public readonly record struct VisitPeriod(long MonthStart, long TodayStart, long Now)
{
    /// <summary>Вычисляет календарные границы в часовом поясе магазина и переводит их в UTC.</summary>
    public static VisitPeriod From(TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        var zone = clock.LocalTimeZone;
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;

        long Timestamp(DateTime time)
        {
            // В час перехода на летнее время локальная граница может отсутствовать.
            while (zone.IsInvalidTime(time))
                time = time.AddMinutes(1);
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(time, zone)).ToUnixTimeMilliseconds();
        }

        return new(Timestamp(local.AddMonths(-1)), Timestamp(local.Date), now.ToUnixTimeMilliseconds());
    }
}
