namespace Alchemist.Desktop.Models;

/// <summary>Сведения о проверяемом архиве стабильного релиза GitHub.</summary>
internal sealed record ReleaseInfo(Version Version, long AssetId, long Size, string Sha256)
{
    internal string Folder => $"Alchemist.CRM-{Version}-win-x64";
}
