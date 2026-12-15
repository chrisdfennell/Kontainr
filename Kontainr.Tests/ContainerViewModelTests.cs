using Docker.DotNet.Models;
using Kontainr.Models;

namespace Kontainr.Tests;

public class ContainerViewModelTests
{
    // Docker 29 sends "Ports": null for a container with no published ports, where earlier
    // versions sent []. The rest is a minimal list entry.
    private static ContainerListResponse Docker29Container(IList<Port>? ports, string network = "bridge") => new()
    {
        ID = "0123456789abcdef0123456789abcdef",
        Names = ["/web"],
        Image = "alpine",
        State = "running",
        Status = "Up 2 minutes",
        Ports = ports!,
        NetworkSettings = new SummaryNetworkSettings
        {
            Networks = new Dictionary<string, EndpointSettings> { [network] = new() }
        }
    };

    [Fact]
    public void A_container_with_null_ports_shows_none()
    {
        var vm = ContainerViewModel.FromApi(Docker29Container(null));

        Assert.Empty(vm.Ports);
        Assert.Equal("-", vm.PortDisplay);
        Assert.Empty(vm.PublicPorts);
    }

    [Fact]
    public void A_host_network_container_with_null_ports_still_qualifies_for_the_exposed_port_lookup()
    {
        var vm = ContainerViewModel.FromApi(Docker29Container(null, network: "host"));

        Assert.True(vm.IsHostNetwork);
        Assert.Empty(vm.Ports);
        Assert.Equal("-", vm.PortDisplay);
    }

    [Fact]
    public void Published_ports_are_shown()
    {
        var vm = ContainerViewModel.FromApi(Docker29Container(
            [new Port { IP = "0.0.0.0", PrivatePort = 80, PublicPort = 8080, Type = "tcp" }]));

        Assert.Equal("8080:80/tcp", vm.PortDisplay);
        Assert.Equal([((ushort)8080, (ushort)80, "tcp")], vm.PublicPorts);
    }

    [Fact]
    public void A_port_published_on_IPv4_and_IPv6_is_shown_once()
    {
        // Docker lists one entry per address family; Kontainr does not show the IP.
        var vm = ContainerViewModel.FromApi(Docker29Container(
        [
            new Port { IP = "0.0.0.0", PrivatePort = 80, PublicPort = 18099, Type = "tcp" },
            new Port { IP = "::", PrivatePort = 80, PublicPort = 18099, Type = "tcp" },
            new Port { IP = "0.0.0.0", PrivatePort = 53, PublicPort = 5353, Type = "udp" },
            new Port { IP = "::", PrivatePort = 53, PublicPort = 5353, Type = "udp" },
            new Port { IP = "0.0.0.0", PrivatePort = 53, PublicPort = 5353, Type = "tcp" },
        ]));

        Assert.Equal("18099:80/tcp, 5353:53/udp, 5353:53/tcp", vm.PortDisplay);
        Assert.Equal(3, vm.PublicPorts.Count());
    }

    [Fact]
    public void A_host_network_port_listed_twice_is_shown_once()
    {
        var vm = ContainerViewModel.FromApi(Docker29Container(
        [
            new Port { IP = "0.0.0.0", PrivatePort = 8080, Type = "tcp" },
            new Port { IP = "::", PrivatePort = 8080, Type = "tcp" },
        ], network: "host"));

        Assert.Equal("8080/tcp", vm.PortDisplay);
        Assert.Single(vm.PublicPorts);
    }
}
