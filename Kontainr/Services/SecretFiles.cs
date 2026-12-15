using System.Collections;

namespace Kontainr.Services;

/// <summary>
/// Docker secrets support: an environment variable <c>NAME__FILE=/run/secrets/x</c> sets the
/// setting <c>NAME</c> to the contents of that file. Works for any setting, e.g.
/// <c>KONTAINR_KEY_PASSPHRASE__FILE</c> or <c>Auth__Password__FILE</c>.
/// </summary>
public static class SecretFiles
{
    private const string Suffix = "__FILE";

    /// <summary>
    /// Returns configuration entries for every <c>*__FILE</c> variable. Add them after the
    /// environment variables so the file wins over the plain variable.
    /// </summary>
    /// <exception cref="InvalidOperationException">A referenced file cannot be read. The message names the variable and path, never the contents.</exception>
    public static Dictionary<string, string?> FromEnvironment(IDictionary environment)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (DictionaryEntry entry in environment)
        {
            if (entry.Key is not string name || entry.Value is not string path
                || name.Length <= Suffix.Length || !name.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(path))
                continue;

            string contents;
            try
            {
                contents = File.ReadAllText(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    $"{name} points at {path}, which cannot be read ({ex.GetType().Name}). " +
                    "Check the secret is mounted and readable by the container's user.", ex);
            }

            // Same mapping as the environment variable provider: "__" separates sections.
            var key = name[..^Suffix.Length].Replace("__", ConfigurationPath.KeyDelimiter);
            values[key] = contents.TrimEnd('\r', '\n');
        }

        return values;
    }
}
