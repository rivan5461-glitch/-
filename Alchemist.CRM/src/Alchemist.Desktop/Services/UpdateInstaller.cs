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
        // Весь пакет уже встроен в EXE. Отдельные DLL нужны только старым установщикам.
        var entry = archive.GetEntry($"{Path.GetFileName(package)}/{Executable}");
        if (entry == null || entry.Length > 600L * 1024 * 1024)
            throw new InvalidDataException("Недопустимое содержимое архива обновления.");

        token.ThrowIfCancellationRequested();
        Directory.CreateDirectory(package);
        entry.ExtractToFile(Path.Combine(package, Executable));
        if (ReadVersion(package) != expected)
            throw new InvalidDataException("Версия приложения в архиве не совпадает с релизом.");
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
        var applied = new Stack<(string Destination, string Backup)>();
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
                File.Move(file.Backup, file.Destination, overwrite: true);
            }
            throw;
        }
    }

    private static void ReplaceFiles(string target, string rollback, Stack<(string, string)> applied)
    {
        Directory.CreateDirectory(rollback);
        foreach (var relative in LegacyFiles.In(target))
        {
            var old = Path.Combine(target, relative);
            var saved = Path.Combine(rollback, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
            File.Move(old, saved);
            applied.Push((old, saved));
        }

        var destination = Path.Combine(target, Executable);
        var backup = Path.Combine(rollback, Executable);
        var temporary = backup + ".new";
        File.Copy(Path.Combine(Root, Executable), temporary);
        File.Replace(temporary, destination, backup);
        applied.Push((destination, backup));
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
