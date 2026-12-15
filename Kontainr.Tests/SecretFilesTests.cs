using System.Collections;
using Kontainr.Services;
using Microsoft.Extensions.Configuration;

namespace Kontainr.Tests;

public class SecretFilesTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kontainr-secrets-" + Guid.NewGuid().ToString("N"));

    public SecretFilesTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string Secret(string name, string content)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, content);
        return path;
    }

    // Mirrors Program.cs: environment variables first, then the secret files on top.
    private static IConfiguration Build(IDictionary env) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(env.Cast<DictionaryEntry>()
                .Select(e => new KeyValuePair<string, string?>(((string)e.Key).Replace("__", ":"), (string?)e.Value)))
            .AddInMemoryCollection(SecretFiles.FromEnvironment(env))
            .Build();

    [Theory]
    [InlineData("s3cret\n")]
    [InlineData("s3cret\r\n")]
    [InlineData("s3cret")]
    public void Reads_the_value_from_the_file_without_the_trailing_newline(string content)
    {
        var env = new Hashtable { ["KONTAINR_KEY_PASSPHRASE__FILE"] = Secret("passphrase", content) };

        Assert.Equal("s3cret", Build(env)["KONTAINR_KEY_PASSPHRASE"]);
    }

    [Fact]
    public void Keeps_other_whitespace_inside_the_secret()
    {
        var env = new Hashtable { ["KONTAINR_KEY_PASSPHRASE__FILE"] = Secret("passphrase", " two words \n") };

        Assert.Equal(" two words ", Build(env)["KONTAINR_KEY_PASSPHRASE"]);
    }

    [Fact]
    public void Maps_double_underscores_to_configuration_sections()
    {
        var env = new Hashtable
        {
            ["Auth__Username__FILE"] = Secret("user", "admin\n"),
            ["Auth__Password__FILE"] = Secret("pass", "correct horse battery staple\n"),
        };

        var config = Build(env);

        Assert.Equal("admin", config["Auth:Username"]);
        Assert.Equal("correct horse battery staple", config["Auth:Password"]);
    }

    [Fact]
    public void The_file_wins_over_the_plain_variable()
    {
        var env = new Hashtable
        {
            ["KONTAINR_KEY_PASSPHRASE"] = "from-env",
            ["KONTAINR_KEY_PASSPHRASE__FILE"] = Secret("passphrase", "from-file\n"),
        };

        Assert.Equal("from-file", Build(env)["KONTAINR_KEY_PASSPHRASE"]);
    }

    [Fact]
    public void The_plain_variable_is_used_when_there_is_no_file_variable()
    {
        var env = new Hashtable { ["KONTAINR_KEY_PASSPHRASE"] = "from-env", ["UNRELATED"] = "x" };

        Assert.Empty(SecretFiles.FromEnvironment(env));
        Assert.Equal("from-env", Build(env)["KONTAINR_KEY_PASSPHRASE"]);
    }

    [Fact]
    public void Ignores_an_empty_file_variable()
    {
        var env = new Hashtable { ["KONTAINR_KEY_PASSPHRASE__FILE"] = "", ["KONTAINR_KEY_PASSPHRASE"] = "from-env" };

        Assert.Equal("from-env", Build(env)["KONTAINR_KEY_PASSPHRASE"]);
    }

    [Fact]
    public void A_missing_file_stops_startup_naming_the_variable_and_path()
    {
        var path = Path.Combine(_dir, "does-not-exist");
        var env = new Hashtable { ["KONTAINR_AUTH_PASSWORD__FILE"] = path };

        var ex = Assert.Throws<InvalidOperationException>(() => SecretFiles.FromEnvironment(env));

        Assert.Contains("KONTAINR_AUTH_PASSWORD__FILE", ex.Message);
        Assert.Contains(path, ex.Message);
    }
}
