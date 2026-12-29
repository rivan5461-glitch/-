using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using Alchemist.Sqlite.Database;

namespace Alchemist.Desktop.Services;

/// <summary>Устанавливает проверенную сборку из временной папки после выхода основной программы.</summary>
internal static class UpdateInstaller
{
    internal const string Executable = "Alchemist.CRM.exe";
    internal const string Database = "Alchemist.db";
    internal const string InstallArgument = "--install-update";
    internal const string CleanupArgument = "--finish-update";
    private const string Prefix = ".alchemist-update-";
    private static readonly string Root = AppContext.BaseDirectory;

    // Запущенные экземпляры разделяют доступ. Установка требует эксклюзивного доступа.
    internal static FileStream OpenLease(string directory, bool exclusive = false) =>
        new(Path.Combine(directory, ".alchemist.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite,
            exclusive ? FileShare.None : FileShare.ReadWrite);

    internal static string CreateStage() =>
        Directory.CreateDirectory(Path.Combine(Root, Prefix + Guid.NewGuid().ToString("N"))).FullName;

    internal static void Unpack(string zip, string package, Version expected, CancellationToken token)
    {
        using var archive = ZipFile.OpenRead(zip);
        string prefix = Path.GetFileName(package) + "/";
        long bytes = 0;
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            string name = entry.FullName.Replace('\\', '/');
            bytes = checked(bytes + entry.Length);
            if (!name.StartsWith(prefix, StringComparison.Ordinal) ||
                !IsPayload(name[prefix.Length..]) || bytes > 600L * 1024 * 1024)
                throw new InvalidDataException("Недопустимое содержимое архива обновления.");

            var target = Path.Combine(package, name[prefix.Length..]);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, overwrite: false);
        }

        foreach (var required in new[] { Executable, "Alchemist.CRM.dll", "coreclr.dll", "e_sqlite3.dll" })
            if (!File.Exists(Path.Combine(package, required)))
                throw new InvalidDataException("Архив обновления неполный.");

        if (ReadVersion(package) != expected)
            throw new InvalidDataException("Версия приложения в архиве не совпадает с релизом.");
    }

    private static bool IsPayload(string relative)
    {
        var parts = relative.Split('/');
        if (parts.Length > 2 || (parts.Length == 2 && parts[0] != "ru"))
            return false;

        var name = parts[^1];
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return false;

        return name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
               name is Executable or "createdump.exe" or "Alchemist.CRM.deps.json" or "Alchemist.CRM.runtimeconfig.json";
    }

    // Установщик запущен из <приложение>/.alchemist-update-<id>/<пакет>/.
    // Произвольный путь назначения из аргументов командной строки не принимается.
    internal static void Install(int parentId)
    {
        var package = new DirectoryInfo(Root);
        var stage = package.Parent;
        if (stage?.Parent is null || !IsStage(stage) ||
            package.Name != $"Alchemist.CRM-{ReadVersion(Root)}-win-x64")
            throw new InvalidOperationException("Не удалось определить папку установки.");

        WaitForExit(parentId);
        var target = stage.Parent.FullName;
        var rollback = Path.Combine(stage.FullName, "rollback");
        var applied = new Stack<(string Destination, string? Backup)>();
        try
        {
            using (OpenLease(target, exclusive: true))
            {
                if (ReadVersion(target) >= ReadVersion(Root))
                    throw new InvalidOperationException("Версия уже установлена.");
                DatabaseBackup.Create(Path.Combine(target, Database), Path.Combine(target, "Alchemist.backup.db"));
                ReplaceFiles(target, rollback, applied);
            }

            using var app = Process.Start(new ProcessStartInfo(Path.Combine(target, Executable))
            {
                WorkingDirectory = target,
                UseShellExecute = false,
                ArgumentList = { CleanupArgument, stage.Name, Environment.ProcessId.ToString() }
            }) ?? throw new IOException("Не удалось запустить новую версию.");
        }
        catch
        {
            while (applied.TryPop(out var file))
            {
                if (file.Backup == null)
                    File.Delete(file.Destination);
                else
                    File.Move(file.Backup, file.Destination, overwrite: true);
            }
            throw;
        }
    }

    private static void ReplaceFiles(string target, string rollback, Stack<(string, string?)> applied)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var source in Directory.EnumerateFiles(Root, "*", options))
        {
            var relative = Path.GetRelativePath(Root, source);
            if (!IsPayload(relative.Replace('\\', '/')))
                throw new InvalidDataException("В пакете обнаружен посторонний файл.");

            var destination = Path.Combine(target, relative);
            var folder = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            if (folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Невозможно обновить файлы через ссылку.");

            var backup = Path.Combine(rollback, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            var temporary = backup + ".new";
            File.Copy(source, temporary);
            if (File.Exists(destination))
            {
                File.Replace(temporary, destination, backup);
                applied.Push((destination, backup));
            }
            else
            {
                File.Move(temporary, destination);
                applied.Push((destination, null));
            }
        }
    }

    private static Version ReadVersion(string path) =>
        Version.Parse(FileVersionInfo.GetVersionInfo(Path.Combine(path, Executable)).ProductVersion!);

    private static void WaitForExit(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            if (!process.WaitForExit(30000))
                throw new IOException("Закройте остальные окна приложения и повторите обновление.");
        }
        catch (ArgumentException)
        {
            // Предыдущий процесс завершился до вызова GetProcessById.
        }
    }

    private static bool IsStage(DirectoryInfo stage) =>
        stage.Name.StartsWith(Prefix, StringComparison.Ordinal) &&
        Guid.TryParseExact(stage.Name[Prefix.Length..], "N", out _) &&
        !stage.Attributes.HasFlag(FileAttributes.ReparsePoint);

    internal static void TryCleanStage(string name, int? installerId = null)
    {
        try
        {
            var stage = new DirectoryInfo(Path.Combine(Root, name));
            if (stage.Parent?.FullName != Path.TrimEndingDirectorySeparator(Root) || !IsStage(stage))
                return;
            if (installerId.HasValue)
                WaitForExit(installerId.Value);
            stage.Delete(recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Debug.WriteLine(ex);
        }
    }
}
