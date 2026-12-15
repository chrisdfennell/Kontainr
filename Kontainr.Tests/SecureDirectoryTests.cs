using Kontainr.Services;

namespace Kontainr.Tests;

public class SecureDirectoryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "kontainr-securedir-" + Guid.NewGuid().ToString("N"));

    public SecureDirectoryTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Creates_a_missing_directory_and_leaves_no_probe_file_behind()
    {
        var path = Path.Combine(_root, "data", "keys");

        SecureDirectory.Create(path);

        Assert.True(Directory.Exists(path));
        Assert.Empty(Directory.EnumerateFileSystemEntries(path));
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(path));
    }

    [Fact]
    public void Reports_a_path_it_cannot_create_with_a_clear_message()
    {
        var file = Path.Combine(_root, "not-a-dir");
        File.WriteAllText(file, "");
        var path = Path.Combine(file, "keys");

        var ex = Assert.Throws<DirectoryNotWritableException>(() => SecureDirectory.Create(path));

        Assert.Equal(path, ex.Path);
        Assert.Contains(path, ex.Message);
        Assert.Contains("10001", ex.Message);
    }

    [Fact]
    public void Reports_a_key_directory_it_cannot_create_in_a_read_only_data_directory()
    {
        // The crash from issue #1: /app/data/keys under a data directory the user cannot write to.
        // (A directory owned by another user, the bind-mount case, needs a second account, so the
        // write probe for that is checked in a container instead.) Root ignores permission bits,
        // and Windows has none to set, so there is nothing to test there.
        if (OperatingSystem.IsWindows() || Environment.UserName == "root") return;

        File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        Assert.Throws<DirectoryNotWritableException>(() => SecureDirectory.Create(Path.Combine(_root, "keys")));
    }
}
