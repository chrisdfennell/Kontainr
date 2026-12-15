using Kontainr.Services;

namespace Kontainr.Tests;

public class DockerEndpointTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Falls_back_to_the_local_socket_when_DOCKER_HOST_is_unset(string? dockerHost)
    {
        Assert.Equal(new Uri("unix:///var/run/docker.sock"), DockerEndpoint.Local(dockerHost, isWindows: false));
        Assert.Equal(new Uri("npipe://./pipe/docker_engine"), DockerEndpoint.Local(dockerHost, isWindows: true));
    }

    [Fact]
    public void Uses_a_socket_proxy_over_tcp()
    {
        var uri = DockerEndpoint.Local("tcp://kontainr-sp:2375", isWindows: false);

        Assert.Equal("tcp", uri.Scheme);
        Assert.Equal("kontainr-sp", uri.Host);
        Assert.Equal(2375, uri.Port);
    }

    [Theory]
    [InlineData("unix:///run/user/1000/docker.sock")]
    [InlineData("npipe://./pipe/docker_engine")]
    [InlineData("http://127.0.0.1:2375")]
    [InlineData(" tcp://10.0.0.5:2375 ")]
    public void Accepts_every_scheme_the_Docker_client_understands(string dockerHost)
    {
        Assert.Equal(new Uri(dockerHost.Trim()), DockerEndpoint.Local(dockerHost, isWindows: false));
    }

    [Theory]
    [InlineData("ssh://user@host")]
    [InlineData("kontainr-sp:2375")]
    [InlineData("/var/run/docker.sock")]
    public void Rejects_what_it_cannot_connect_to_with_a_message_naming_DOCKER_HOST(string dockerHost)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => DockerEndpoint.Local(dockerHost, isWindows: false));
        Assert.Contains("DOCKER_HOST", ex.Message);
    }
}
