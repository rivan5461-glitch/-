using Alchemist.Application.Exceptions;
using Microsoft.Data.Sqlite;

namespace Alchemist.Sqlite.Database;

/// <summary>Создание и обновление схемы базы в одной транзакции.</summary>
internal static class DatabaseSchema
{
    internal static void Initialize(SqliteConnection db)
    {
        using var transaction = db.BeginTransaction();
        using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        var version = (long)command.ExecuteScalar()!;
        if (version > 1)
            throw new CustomerException("База создана в более новой версии. Обновите приложение.");
        if (version == 1)
            return;

        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Customers (
                Id INTEGER PRIMARY KEY,
                FullName TEXT NOT NULL,
                Phone TEXT NOT NULL UNIQUE,
                RegisteredAt INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Visits (
                Id INTEGER PRIMARY KEY,
                CustomerId INTEGER NOT NULL REFERENCES Customers(Id),
                VisitedAt INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_Visits_Customer_Time ON Visits(CustomerId, VisitedAt);
            PRAGMA user_version = 1;
            """;
        command.ExecuteNonQuery();
        transaction.Commit();
    }
}
