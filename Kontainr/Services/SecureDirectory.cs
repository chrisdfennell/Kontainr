namespace Kontainr.Services;

/// <summary>
/// Directory creation for locations holding secrets (the settings file, the Data
/// Protection key ring). Everything Kontainr persists is sensitive enough that it
/// should not be group- or world-readable.
/// </summary>
public static class SecureDirectory
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>
    /// Creates the directory if needed and, on Unix, restricts it to the owner (0700).
    /// Permission changes are best-effort: a bind-mounted host directory may be owned by
    /// another user, and failing to tighten it is not a reason to refuse to start.
    /// Not being able to write to it is.
    /// </summary>
    /// <exception cref="DirectoryNotWritableException">The directory cannot be created or written to.</exception>
    public static DirectoryInfo Create(string path, ILogger? logger = null)
    {
        DirectoryInfo info;
        try
        {
            info = OperatingSystem.IsWindows()
                ? Directory.CreateDirectory(path)
                : Directory.CreateDirectory(path, OwnerOnly);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            throw new DirectoryNotWritableException(path, ex);
        }

        if (!OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(path, OwnerOnly);
            }
            catch (Exception ex)
            {
                logger?.LogWarning(
                    "Could not restrict permissions on {Path} ({Reason}). Ensure it is not readable by other users — " +
                    "it holds credentials and encryption keys.", path, ex.Message);
            }
        }

        // An existing directory (a bind mount owned by another user) gets past CreateDirectory
        // but not the first real write, which would then fail deep inside SQLite or Data Protection.
        try
        {
            var probe = Path.Combine(path, $".kontainr-write-test-{Guid.NewGuid():N}");
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            throw new DirectoryNotWritableException(path, ex);
        }

        return info;
    }
}

public sealed class DirectoryNotWritableException(string path, Exception inner) : Exception(
    $"Kontainr cannot write to {path} ({inner.Message}). The image runs as UID 10001 unless you set a " +
    $"different user. If {path} is a bind mount, give that user the host directory " +
    "(sudo chown -R 10001:10001 <host directory>), or run the container as the directory's owner " +
    "(user: \"<uid>:<gid>\" in compose, --user on docker run). A named volume needs neither.", inner)
{
    public string Path { get; } = path;
}
