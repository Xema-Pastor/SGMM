using System.Net.Http;

namespace SGMM.App.Icons;

/// <summary>Descarga de más iconos para una biblioteca (la usa el panel de iconos).</summary>
public interface IIconDownloadService
{
    /// <summary>Si ya está descargado todo lo que se puede descargar.</summary>
    bool IsDownloaded { get; }

    /// <summary>Descripción para el usuario: qué se descarga, de dónde y dónde se guarda.</summary>
    string Description { get; }

    /// <summary>Descarga los iconos y los añade a la biblioteca.</summary>
    /// <param name="progress">Progreso, de 0 a 1.</param>
    /// <param name="cancellationToken">Cancelación.</param>
    /// <exception cref="HttpRequestException">Si falla la descarga.</exception>
    /// <exception cref="System.IO.InvalidDataException">Si lo descargado no es lo esperado.</exception>
    Task DownloadAsync(IProgress<double>? progress, CancellationToken cancellationToken);
}

/// <summary>Descarga la colección completa de Tabler Icons de jsDelivr.</summary>
/// <param name="provider">Biblioteca Tabler.</param>
public sealed class TablerDownloadService(TablerIconProvider provider) : IIconDownloadService
{
    private static readonly Lazy<HttpClient> Http = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("SGMM");
        return client;
    });

    /// <inheritdoc />
    public bool IsDownloaded => provider.IsFullSetAvailable;

    /// <inheritdoc />
    public string Description =>
        $"Descarga los más de 5.000 iconos de contorno de Tabler Icons {TablerIconProvider.Version} (unos 5 MB, licencia MIT) " +
        $"desde {TablerIconProvider.CdnBase} y los guarda en {provider.DownloadFolder}.";

    /// <inheritdoc />
    public Task DownloadAsync(IProgress<double>? progress, CancellationToken cancellationToken) =>
        provider.DownloadFullSetAsync(Http.Value, progress, cancellationToken);
}
