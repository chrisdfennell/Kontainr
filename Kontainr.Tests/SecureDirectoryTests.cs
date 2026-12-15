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
    public void Reports_an_existing_directory_it_cannot_write_to()
    {
        // The bind-mount case from issue #1: the directory exists but belongs to someone else.
        // Root ignores permission bits, and Windows has none to set, so there is nothing to test there.
        if (OperatingSystem.IsWindows() || Environment.UserName == "root") return;

        File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        Assert.Throws<DirectoryNotWritableException>(() => SecureDirectory.Create(_root));
        Assert.Throws<DirectoryNotWritableException>(() => SecureDirectory.Create(Path.Combine(_root, "keys")));
    }
}
