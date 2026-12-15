using Kontainr.Services;
using Microsoft.Extensions.Configuration;

namespace Kontainr.Tests;

public class KontainrPathsTests
{
    private static readonly string ContentRoot = Path.Combine(Path.GetTempPath(), "kontainr-root");

    private static IConfiguration Config(params (string Key, string Value)[] entries) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(entries.Select(e => new KeyValuePair<string, string?>(e.Key, e.Value)))
            .Build();

    [Fact]
    public void Defaults_put_keys_and_metrics_db_inside_the_data_directory()
    {
        var paths = KontainrPaths.FromConfiguration(Config(), ContentRoot);

        var data = Path.Combine(ContentRoot, "data");
        Assert.Equal(data, paths.DataDir);
        Assert.Equal(Path.Combine(data, "keys"), paths.KeysDir);
        Assert.Equal(Path.Combine(data, "kontainr-metrics.db"), paths.MetricsDbPath);
    }

    [Fact]
    public void A_single_data_volume_holds_everything_when_only_KONTAINR_DATA_is_set()
    {
        var paths = KontainrPaths.FromConfiguration(Config(("KONTAINR_DATA", "/app/data")), ContentRoot);

        Assert.Equal("/app/data", paths.DataDir);
        Assert.Equal(Path.Combine("/app/data", "keys"), paths.KeysDir);
        Assert.Equal(Path.Combine("/app/data", "kontainr-metrics.db"), paths.MetricsDbPath);
    }

    [Fact]
    public void KONTAINR_KEYS_moves_only_the_key_ring()
    {
        var paths = KontainrPaths.FromConfiguration(
            Config(("KONTAINR_DATA", "/app/data"), ("KONTAINR_KEYS", "/app/keys")), ContentRoot);

        Assert.Equal("/app/keys", paths.KeysDir);
        Assert.Equal(Path.Combine("/app/data", "kontainr-metrics.db"), paths.MetricsDbPath);
    }

    [Fact]
    public void Empty_values_fall_back_to_the_defaults()
    {
        var paths = KontainrPaths.FromConfiguration(
            Config(("KONTAINR_DATA", ""), ("KONTAINR_KEYS", " ")), ContentRoot);

        Assert.Equal(Path.Combine(ContentRoot, "data"), paths.DataDir);
        Assert.Equal(Path.Combine(ContentRoot, "data", "keys"), paths.KeysDir);
    }
}
