using Alchemist.Application.Exceptions;
using Alchemist.Application.Interfaces;
using Alchemist.Application.Models;
using Alchemist.Domain.Models;
using Alchemist.Sqlite.Database;
using Alchemist.Sqlite.Queries;
using Microsoft.Data.Sqlite;

namespace Alchemist.Sqlite.Repositories;

/// <summary>Локальное хранилище SQLite с отдельным соединением на операцию.</summary>
public sealed class SqliteCustomerStore(string path) : ICustomerStore
{
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = Path.GetFullPath(path),
        ForeignKeys = true,
        DefaultTimeout = 5,
        Pooling = false
    }.ToString();

    /// <summary>Создаёт схему первой версии. Не изменяет базы более новых версий.</summary>
    public Task InitializeAsync() => Task.Run(() =>
    {
        using var db = Open();
        DatabaseSchema.Initialize(db);
    });

    /// <summary>Атомарно добавляет запись или сообщает о совпадении номера.</summary>
    public Task<long> InsertAsync(CustomerProfile profile, long registeredAt) => Task.Run(() =>
    {
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            INSERT INTO Customers (FullName, Phone, RegisteredAt)
            VALUES ($name, $phone, $now) ON CONFLICT(Phone) DO NOTHING RETURNING Id;
            """;
        command.Parameters.AddWithValue("$name", profile.FullName);
        command.Parameters.AddWithValue("$phone", profile.Phone);
        command.Parameters.AddWithValue("$now", registeredAt);
        return command.ExecuteScalar() as long? ??
            throw new CustomerException("Этот номер уже зарегистрирован. Найдите клиента по телефону.");
    });

    /// <summary>Проверяет существование клиента и записывает визит одной командой.</summary>
    public Task AddVisitAsync(long customerId, long visitedAt) => Task.Run(() =>
    {
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            INSERT INTO Visits (CustomerId, VisitedAt)
            SELECT Id, $now FROM Customers WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", customerId);
        command.Parameters.AddWithValue("$now", visitedAt);
        if (command.ExecuteNonQuery() == 0)
            throw new CustomerException("Клиент не найден. Обновите список и повторите выбор.");
    });

    /// <summary>Выполняет синхронные операции провайдера SQLite вне потока интерфейса.</summary>
    public Task<CustomerPage> ReadAsync(CustomerQuery query, VisitPeriod period, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            using var db = Open();
            return RegistryReader.Read(db, query, period, cancellationToken);
        }, cancellationToken);

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        try
        {
            db.Open();
            return db;
        }
        catch
        {
            db.Dispose();
            throw;
        }
    }
}
