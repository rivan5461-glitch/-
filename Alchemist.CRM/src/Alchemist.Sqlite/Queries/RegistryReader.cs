using System.Globalization;
using Alchemist.Application.Models;
using Alchemist.Domain.Models;
using Alchemist.Domain.Rules;
using Microsoft.Data.Sqlite;

namespace Alchemist.Sqlite.Queries;

/// <summary>Агрегирует посещения в SQLite до фильтрации и разбиения на страницы.</summary>
internal static class RegistryReader
{
    private static readonly CompareInfo Russian = CultureInfo.GetCultureInfo("ru-RU").CompareInfo;
    private const string Summary = """
        WITH Counters AS (
            SELECT c.Id, c.FullName, c.Phone, COUNT(v.Id) AS Total,
                   COUNT(v.Id) FILTER (WHERE v.VisitedAt >= $month) AS Month,
                   COUNT(v.Id) FILTER (WHERE v.VisitedAt >= $today) AS Today,
                   MAX(v.VisitedAt) AS LastVisit
            FROM Customers c LEFT JOIN Visits v
                ON v.CustomerId = c.Id AND v.VisitedAt <= $now
            GROUP BY c.Id
        ), Registry AS (
            SELECT *, loyalty_tag(Total, Month) AS Tag FROM Counters
        )
        """;

    private const string Filter = """
        ($search = '' OR contains_name(FullName, $search) OR ($digits <> '' AND instr(Phone, $digits) > 0))
        AND ($tag IS NULL OR Tag = $tag)
        AND ($minTotal IS NULL OR Total >= $minTotal)
        AND ($maxTotal IS NULL OR Total <= $maxTotal)
        AND ($minMonth IS NULL OR Month >= $minMonth)
        AND ($maxMonth IS NULL OR Month <= $maxMonth)
        """;

    internal static CustomerPage Read(SqliteConnection db, CustomerQuery query, VisitPeriod period, CancellationToken token)
    {
        db.CreateCollation("RU", (x, y) => Russian.Compare(x, y, CompareOptions.IgnoreCase));
        db.CreateFunction("contains_name", (string name, string part) =>
            Russian.IndexOf(name, part, CompareOptions.IgnoreCase) >= 0, isDeterministic: true);
        db.CreateFunction("loyalty_tag", (int total, int month) => (int?)Loyalty.Tag(total, month), isDeterministic: true);

        using var transaction = db.BeginTransaction(deferred: true);
        using var command = db.CreateCommand();
        command.Transaction = transaction;
        BindParameters(command.Parameters, query, period);
        command.CommandText = $"""
            {Summary}
            SELECT COUNT(*), COALESCE(SUM(Today), 0), COUNT(*) FILTER (WHERE Tag = {(int)CustomerTag.Regular}),
                   COUNT(*) FILTER (WHERE {Filter})
            FROM Registry;
            """;
        StoreTotals totals;
        int matches;
        using (var reader = command.ExecuteReader())
        {
            reader.Read();
            totals = new(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));
            matches = reader.GetInt32(3);
        }

        token.ThrowIfCancellationRequested();
        int pages = Math.Max(1, (int)Math.Ceiling((double)matches / query.PageSize));
        int page = Math.Min(query.Page, pages);
        if (matches == 0)
            return new([], 0, page, pages, totals);

        // В текст запроса попадают только ключи из белого списка.
        var order = query.Order switch
        {
            CustomerOrder.Registration => "Id",
            CustomerOrder.FullName => "FullName COLLATE RU",
            CustomerOrder.Phone => "Phone",
            CustomerOrder.Total => "Total",
            CustomerOrder.Month => "Month",
            CustomerOrder.LastVisit => "LastVisit",
            CustomerOrder.Tag => "Tag",
            _ => throw new ArgumentOutOfRangeException(nameof(query))
        };
        var direction = query.Descending ? "DESC" : "ASC";
        command.CommandText = $"""
            {Summary}
            SELECT Id, FullName, Phone, Total, Month, LastVisit FROM Registry
            WHERE {Filter}
            ORDER BY {order} {direction} NULLS LAST, Id DESC LIMIT $take OFFSET $skip;
            """;
        command.Parameters.AddWithValue("$take", query.PageSize);
        command.Parameters.AddWithValue("$skip", (page - 1) * query.PageSize);
        using var rows = command.ExecuteReader();
        var items = new List<CustomerRow>(query.PageSize);
        while (rows.Read())
        {
            token.ThrowIfCancellationRequested();
            items.Add(new(rows.GetInt64(0), rows.GetString(1), rows.GetString(2),
                rows.GetInt32(3), rows.GetInt32(4),
                rows.IsDBNull(5) ? null : DateTimeOffset.FromUnixTimeMilliseconds(rows.GetInt64(5))));
        }

        return new(items, matches, page, pages, totals);
    }

    private static void BindParameters(SqliteParameterCollection parameters, CustomerQuery query, VisitPeriod period)
    {
        var search = CustomerProfile.NormalizeSpaces(query.Search);
        var digits = search.Any(char.IsLetter) ? "" : CustomerProfile.PhoneDigits(search);
        if (digits is { Length: 11 } && digits[0] == '8' && !search.StartsWith('+'))
            digits = "7" + digits[1..];

        parameters.AddWithValue("$month", period.MonthStart);
        parameters.AddWithValue("$today", period.TodayStart);
        parameters.AddWithValue("$now", period.Now);
        parameters.AddWithValue("$search", search);
        parameters.AddWithValue("$digits", digits);
        parameters.AddWithValue("$tag", (object?)(int?)query.Tag ?? DBNull.Value);
        parameters.AddWithValue("$minTotal", (object?)query.MinTotal ?? DBNull.Value);
        parameters.AddWithValue("$maxTotal", (object?)query.MaxTotal ?? DBNull.Value);
        parameters.AddWithValue("$minMonth", (object?)query.MinMonth ?? DBNull.Value);
        parameters.AddWithValue("$maxMonth", (object?)query.MaxMonth ?? DBNull.Value);
    }
}
