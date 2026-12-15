namespace Kontainr.Services;

/// <summary>
/// The endpoint of the "local" Docker host: <c>DOCKER_HOST</c> when set (e.g. a socket proxy
/// at <c>tcp://socket-proxy:2375</c>), otherwise the platform's default socket.
/// </summary>
public static class DockerEndpoint
{
    // The schemes Docker.DotNet can connect to; tcp is plain HTTP, as with the docker CLI.
    private static readonly string[] SupportedSchemes = ["tcp", "http", "https", "unix", "npipe"];

    public static Uri Local() =>
        Local(Environment.GetEnvironmentVariable("DOCKER_HOST"), OperatingSystem.IsWindows());

    public static Uri Local(string? dockerHost, bool isWindows)
    {
        if (string.IsNullOrWhiteSpace(dockerHost))
            return new Uri(isWindows ? "npipe://./pipe/docker_engine" : "unix:///var/run/docker.sock");

        if (Uri.TryCreate(dockerHost.Trim(), UriKind.Absolute, out var uri)
            && SupportedSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase)
            && (uri.Scheme is "unix" or "npipe" || !string.IsNullOrEmpty(uri.Host)))
            return uri;

        throw new InvalidOperationException(
            $"DOCKER_HOST is set to '{dockerHost}', which Kontainr cannot connect to. Use tcp://host:port " +
            "(for example a socket proxy), unix:///path/to/docker.sock, or unset it to use /var/run/docker.sock.");
    }
}
