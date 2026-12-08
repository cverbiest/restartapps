using System.Net;

namespace DevWorkspaceLauncher.Tests;

public class HostChecksTests
{
    [Theory]
    [InlineData("server.example.com", "server.example.com", null)]
    [InlineData(" 10.1.2.3 ", "10.1.2.3", null)]
    [InlineData("server:443", "server", 443)]
    [InlineData("fe80::1", "fe80::1", null)]
    [InlineData("[fe80::1]", "fe80::1", null)]
    [InlineData("[fe80::1]:3389", "fe80::1", 3389)]
    public void Parses_host_and_optional_port(string target, string host, int? port)
    {
        Assert.Equal((host, port), HostChecks.Parse(target));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("server:")]
    [InlineData("server:0")]
    [InlineData("server:70000")]
    [InlineData("server:http")]
    [InlineData(":443")]
    [InlineData("two words")]
    [InlineData("[fe80::1]x")]
    public void Rejects_what_is_no_host(string target)
    {
        Assert.Null(HostChecks.Parse(target));
    }

    [Fact]
    public void Added_check_has_its_own_id_and_is_kept_by_set_with_nothing_else()
    {
        var config = new ConfigurationFile();
        var settings = HostChecks.Add(config, "  ", "dev-host-01:22", "Add routes");

        Assert.StartsWith(HostChecks.IdPrefix, settings.Id);
        Assert.Null(settings.Name);
        Assert.Equal(NetworkKind.Host, settings.Kind);

        // Clearing name, hidden and connect removes an adapter's settings, but not a host check.
        NetworkInterfaceSettings.Set(config, HostChecks.Status(settings, reachable: false, null), null, false, null);

        Assert.Same(settings, Assert.Single(config.NetworkInterfaces));
        Assert.Null(settings.Connect);
        Assert.Equal("dev-host-01:22", settings.Host);
    }

    [Fact]
    public void Host_checks_are_not_listed_as_absent_adapters()
    {
        var config = new ConfigurationFile();
        HostChecks.Add(config, "Dev network", "dev-host-01", null);

        Assert.Empty(NetworkInterfaceSettings.WithAbsent([], config.NetworkInterfaces));
    }

    [Fact]
    public void Status_says_reachable_and_shows_the_address()
    {
        var settings = new NetworkInterfaceSettings { Id = "host:1", Host = "dev-host-01:22", Name = "Dev" };

        var reachable = HostChecks.Status(settings, reachable: true, IPAddress.Parse("10.1.2.3"));
        var unreachable = HostChecks.Status(settings, reachable: false, null);

        Assert.Equal(NetworkKind.Host, reachable.Kind);
        Assert.Equal("Reachable", reachable.StatusText);
        Assert.Equal("10.1.2.3", reachable.PrimaryAddress);
        Assert.Equal("Dev", reachable.DisplayName(settings));
        Assert.Contains(("Checked by", "TCP connection to port 22"), reachable.Details(settings));
        Assert.Equal("Not reachable", unreachable.StatusText);
    }

    [Fact]
    public async Task Loopback_answers_a_ping()
    {
        var status = await HostChecks.CheckAsync(new NetworkInterfaceSettings { Id = "host:1", Host = "127.0.0.1" });

        Assert.True(status.Connected);
    }

    [Fact]
    public async Task A_closed_port_is_not_reachable()
    {
        // Port 1 on loopback is closed on any normal machine: refused at once.
        var status = await HostChecks.CheckAsync(new NetworkInterfaceSettings { Id = "host:1", Host = "127.0.0.1:1" });

        Assert.False(status.Connected);
    }

    [Theory]
    [InlineData("server.example.com", HostCheckMethod.Ping, "server.example.com", null)]
    [InlineData("server:22", HostCheckMethod.Tcp, "server", 22)]
    [InlineData("[fe80::1]:3389", HostCheckMethod.Tcp, "fe80::1", 3389)]
    [InlineData("https://intranet.example.com/health", HostCheckMethod.Http, "intranet.example.com", 443)]
    [InlineData("http://10.1.2.3:8080/", HostCheckMethod.Http, "10.1.2.3", 8080)]
    public void Parses_the_method_from_the_target(string target, HostCheckMethod method, string host, int? port)
    {
        var parsed = HostChecks.ParseTarget(target);

        Assert.NotNull(parsed);
        Assert.Equal((method, host, port), (parsed.Method, parsed.Host, parsed.Port));
        Assert.Equal(target, parsed.ToString());
    }

    [Theory]
    [InlineData("https://")]
    [InlineData("http://two words")]
    [InlineData("ftp://server")]
    public void Rejects_what_is_no_target(string target) => Assert.Null(HostChecks.ParseTarget(target));

    [Fact]
    public void Tcp_target_puts_brackets_round_an_ipv6_address() =>
        Assert.Equal("[fe80::1]:22", new HostCheckTarget(HostCheckMethod.Tcp, "fe80::1", 22).ToString());

    [Theory]
    [InlineData("server", "Ping")]
    [InlineData("server:22", "TCP connection to port 22")]
    [InlineData("https://server/", "HTTPS request (any response counts)")]
    public void Method_says_how_it_is_tried(string target, string method) => Assert.Equal(method, HostChecks.Method(target));

    [Fact]
    public async Task Http_check_counts_any_response_as_reachable()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            var stream = client.GetStream();
            var buffer = new byte[4096];
            await stream.ReadAsync(buffer);
            var response = "HTTP/1.1 401 Unauthorized\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray();
            await stream.WriteAsync(response);
        });

        var status = await HostChecks.CheckAsync(new NetworkInterfaceSettings { Id = "host:1", Host = $"http://127.0.0.1:{port}/" });
        await server;

        Assert.True(status.Connected);
    }

    [Fact]
    public async Task Http_check_without_a_server_is_not_reachable()
    {
        var status = await HostChecks.CheckAsync(new NetworkInterfaceSettings { Id = "host:1", Host = "http://127.0.0.1:1/" });

        Assert.False(status.Connected);
    }
}
