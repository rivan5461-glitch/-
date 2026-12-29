using Microsoft.Data.Sqlite;

namespace Alchemist.Sqlite.Database;

/// <summary>Создаёт согласованный снимок рабочей базы перед заменой приложения.</summary>
public static class DatabaseBackup
{
    /// <summary>Публикует новую копию только после успешного завершения резервирования SQLite.</summary>
    public static void Create(string databasePath, string backupPath)
    {
        string temporary = backupPath + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var source = Open(databasePath, SqliteOpenMode.ReadOnly))
            using (var destination = Open(temporary, SqliteOpenMode.ReadWriteCreate))
                source.BackupDatabase(destination);

            File.Move(temporary, backupPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = mode, Pooling = false
        }.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
