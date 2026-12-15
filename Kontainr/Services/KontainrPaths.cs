namespace Kontainr.Services;

/// <summary>
/// Where Kontainr keeps its files. Everything defaults to one data directory, so a single
/// volume on <c>/app/data</c> is all a container needs.
/// </summary>
public sealed record KontainrPaths(string DataDir, string KeysDir)
{
    public string MetricsDbPath => Path.Combine(DataDir, "kontainr-metrics.db");

    public static KontainrPaths FromConfiguration(IConfiguration config, string contentRoot)
    {
        var dataDir = NonEmpty(config["KONTAINR_DATA"]) ?? Path.Combine(contentRoot, "data");

        // The key ring can live on a separate volume from the data it protects, so that a
        // backup or a shared mount of the data directory does not also hand over the keys.
        var keysDir = NonEmpty(config["KONTAINR_KEYS"]) ?? Path.Combine(dataDir, "keys");

        return new KontainrPaths(dataDir, keysDir);
    }

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
