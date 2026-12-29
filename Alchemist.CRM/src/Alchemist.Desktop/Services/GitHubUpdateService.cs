using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Alchemist.Desktop.Interfaces;
using Alchemist.Desktop.Models;

namespace Alchemist.Desktop.Services;

/// <summary>Анонимный клиент GitHub Releases. Не передаёт на сервер данные магазина.</summary>
internal sealed class GitHubUpdateService : IUpdateService
{
    private const long MaxArchiveSize = 250L * 1024 * 1024;
    private static readonly string AppVersion = typeof(GitHubUpdateService).Assembly.GetName().Version!.ToString(3);
    private static readonly HttpClient Client = new()
    {
        BaseAddress = new Uri("https://api.github.com/repos/rivan5461-glitch/-/releases/"),
        DefaultRequestHeaders = { UserAgent = { new ProductInfoHeaderValue("Alchemist-CRM", AppVersion) } }
    };

    /// <summary>Текущая версия без номера ревизии.</summary>
    public Version Current { get; } = Version.Parse(AppVersion);

    /// <summary>Читает последний опубликованный стабильный релиз и ищет архив Windows x64.</summary>
    public async Task<ReleaseInfo?> CheckAsync(CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using var response = await Client.GetAsync("latest", timeout.Token);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(timeout.Token));
        var root = json.RootElement;
        var tag = root.GetProperty("tag_name").GetString()?.TrimStart('v');
        if (!Version.TryParse(tag, out var version) || version.Build < 0 || version.Revision >= 0)
            throw new InvalidDataException("Некорректный номер релиза.");
        if (version <= Current || root.GetProperty("prerelease").GetBoolean() || root.GetProperty("draft").GetBoolean())
            return null;

        var archive = $"Alchemist.CRM-{version}-win-x64.zip";
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != archive)
                continue;

            var size = asset.GetProperty("size").GetInt64();
            var digest = asset.GetProperty("digest").GetString();
            if (size is <= 0 or > MaxArchiveSize || digest is not { Length: 71 } ||
                !digest.StartsWith("sha256:", StringComparison.Ordinal) || !digest[7..].All(char.IsAsciiHexDigit))
                throw new InvalidDataException("Не удалось проверить параметры архива.");

            return new(version, asset.GetProperty("id").GetInt64(), size, digest[7..]);
        }

        throw new InvalidDataException("Архив Windows x64 отсутствует в релизе.");
    }

    /// <summary>Проверяет SHA-256 при загрузке, затем запускает установку из отдельной папки.</summary>
    public async Task PrepareAsync(ReleaseInfo release, IProgress<int> progress, CancellationToken token)
    {
        if (Path.GetFileName(Environment.ProcessPath) != UpdateInstaller.Executable ||
            File.Exists(Path.Combine(AppContext.BaseDirectory, "Alchemist.CRM.runtimeconfig.json")))
            throw new InvalidOperationException("Для автообновления запустите приложение из распакованного релиза.");

        var stage = UpdateInstaller.CreateStage();
        try
        {
            var zip = Path.Combine(stage, "release.zip");
            var package = Path.Combine(stage, release.Folder);
            await DownloadAsync(release, zip, progress, token);
            await Task.Run(() => UpdateInstaller.Unpack(zip, package, release.Version, token), token);
            token.ThrowIfCancellationRequested();

            using var installer = Process.Start(new ProcessStartInfo(Path.Combine(package, UpdateInstaller.Executable))
            {
                WorkingDirectory = package,
                UseShellExecute = false,
                ArgumentList = { UpdateInstaller.InstallArgument, Environment.ProcessId.ToString() }
            }) ?? throw new IOException("Установщик не запустился.");
        }
        catch
        {
            UpdateInstaller.TryCleanStage(stage);
            throw;
        }
    }

    private static async Task DownloadAsync(ReleaseInfo release, string path, IProgress<int> progress, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(8));
        var ct = timeout.Token;
        using var request = new HttpRequestMessage(HttpMethod.Get, $"assets/{release.AssetId}");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(ct);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long total = 0;
        int percent = -1;
        int count;
        while ((count = await source.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            total += count;
            if (total > release.Size)
                throw new InvalidDataException("Размер файла превышает указанный в релизе.");
            hash.AppendData(buffer, 0, count);
            await output.WriteAsync(buffer.AsMemory(0, count), ct).ConfigureAwait(false);
            var next = (int)(100 * total / release.Size);
            if (next != percent)
                progress.Report(percent = next);
        }

        if (total != release.Size ||
            !Convert.ToHexString(hash.GetHashAndReset()).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Контрольная сумма скачанного архива не совпадает с релизом.");
    }
}
