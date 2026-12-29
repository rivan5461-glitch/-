using Alchemist.Desktop.Models;

namespace Alchemist.Desktop.Interfaces;

/// <summary>Проверяет доступность релиза и передаёт подтверждённое обновление установщику.</summary>
internal interface IUpdateService
{
    /// <summary>Версия запущенной сборки из общего файла VERSION.</summary>
    Version Current { get; }

    /// <summary>Возвращает только более новую совместимую версию.</summary>
    Task<ReleaseInfo?> CheckAsync(CancellationToken token);

    /// <summary>Загружает и проверяет архив. После запуска установщика основной процесс должен завершиться.</summary>
    Task PrepareAsync(ReleaseInfo release, IProgress<int> progress, CancellationToken token);
}
