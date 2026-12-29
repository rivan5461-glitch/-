using System.IO;
using System.Text.Json;

namespace Alchemist.Desktop.Services;

/// <summary>Определяет файлы прежней установки по её манифесту зависимостей.</summary>
internal static class LegacyFiles
{
    internal static IEnumerable<string> In(string folder)
    {
        const string manifest = "Alchemist.CRM.deps.json";
        var path = Path.Combine(folder, manifest);
        if (!File.Exists(path))
            yield break;

        using var json = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = json.RootElement;
        var target = root.GetProperty("runtimeTarget").GetProperty("name").GetString()!;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var library in root.GetProperty("targets").GetProperty(target).EnumerateObject())
        foreach (var group in library.Value.EnumerateObject())
        {
            if (group.Name is not ("runtime" or "native"))
                continue;
            foreach (var entry in group.Value.EnumerateObject())
                names.Add(Path.GetFileName(entry.Name));
        }

        foreach (var file in Directory.EnumerateFiles(folder))
        {
            var name = Path.GetFileName(file);
            if (name is manifest or "Alchemist.CRM.runtimeconfig.json" ||
                (names.Contains(name) && (name == "createdump.exe" || name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))))
                yield return name;
        }

        var resources = new DirectoryInfo(Path.Combine(folder, "ru"));
        if (!resources.Exists || resources.Attributes.HasFlag(FileAttributes.ReparsePoint))
            yield break;
        foreach (var file in resources.EnumerateFiles("*.resources.dll"))
            if (names.Contains(file.Name[..^".resources.dll".Length] + ".dll"))
                yield return Path.Combine("ru", file.Name);
    }
}
