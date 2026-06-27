using WgConfig;
using WgConfig.Exceptions;

namespace WgConfig.Tests;

public class WgServerConfigTests
{
    private const string SampleConfig = """
        [Interface]
        Address = 10.0.0.1/24
        ListenPort = 51820
        PrivateKey = AAA=

        PostUp = iptables -t nat -A POSTROUTING -s 10.0.0.0/24 -o enx5 -j MASQUERADE
        PostUp = iptables -A FORWARD -i wg0 -j ACCEPT
        PostUp = iptables -A FORWARD -o wg0 -j ACCEPT

        PostDown = iptables -t nat -D POSTROUTING -s 10.0.0.0/24 -o enx5 -j MASQUERADE
        PostDown = iptables -D FORWARD -i wg0 -j ACCEPT
        PostDown = iptables -D FORWARD -o wg0 -j ACCEPT

        [Peer]
        # Name = peer_pc1
        PublicKey = AAA=
        PresharedKey = BBB=
        AllowedIPs = 10.8.2.2/32

        [Peer]
        # Name = peer_pc2
        PublicKey = AAA=
        PresharedKey = BBB=
        AllowedIPs = 10.8.2.3/32

        #! [Peer]
        #! Name = peer_pc3
        #! PublicKey = AAA=
        #! PresharedKey = BBB=
        #! AllowedIPs = 10.8.2.10/32
        """;

    [Fact]
    public void Parse_ReadsInterfaceAndPeers()
    {
        var config = WgServerConfig.Parse(SampleConfig);

        Assert.Equal("10.0.0.1/24", config.Interface.Address);
        Assert.Equal(3, config.Peers.Count);
        Assert.Equal("peer_pc1", config.Peers[0].Name);
        Assert.Equal("peer_pc2", config.Peers[1].Name);
        Assert.Equal("peer_pc3", config.Peers[2].Name);
        Assert.True(config.Peers[0].Enabled);
        Assert.True(config.Peers[1].Enabled);
        Assert.False(config.Peers[2].Enabled);
    }

    [Fact]
    public void FindPeerByName_ReturnsPeer()
    {
        var config = WgServerConfig.Parse(SampleConfig);
        var peer = config.FindPeerByName("peer_pc2");

        Assert.NotNull(peer);
        Assert.Equal("10.8.2.3/32", peer.AllowedIPs);
    }

    [Fact]
    public void EnableDisabledPeer_RemovesDisablePrefix()
    {
        var config = WgServerConfig.Parse(SampleConfig);
        var peer = config.FindPeerByName("peer_pc3")!;

        peer.Enabled = true;

        var text = config.ToConfigString();
        Assert.Contains("[Peer]", text);
        Assert.Contains("# Name = peer_pc3", text);
        Assert.DoesNotContain("#! [Peer]", text);
        Assert.DoesNotContain("#! Name = peer_pc3", text);
    }

    [Fact]
    public void AddPeer_WithoutAllowedIps_AssignsNextIp()
    {
        var config = WgServerConfig.Parse(SampleConfig);
        var peer = config.AddPeer("peer_new");

        Assert.Equal("10.8.2.11/32", peer.Item1.AllowedIPs);
        Assert.False(string.IsNullOrWhiteSpace(peer.Item1.PublicKey));
        Assert.False(string.IsNullOrWhiteSpace(peer.Item1.PresharedKey));
    }

    [Fact]
    public void AddPeer_WithConflictingIp_Throws()
    {
        var config = WgServerConfig.Parse(SampleConfig);

        Assert.Throws<PeerIpConflictException>(() => config.AddPeer("peer_dup", "10.8.2.2/32"));
    }

    [Fact]
    public void AddPeer_DuplicateName_Throws()
    {
        var config = WgServerConfig.Parse(SampleConfig);

        Assert.Throws<DuplicatePeerNameException>(() => config.AddPeer("peer_pc1"));
    }

    [Fact]
    public void Parse_InterfaceOnly_Works()
    {
        const string interfaceOnly = """
            [Interface]
            Address = 10.0.0.1/24
            PrivateKey = AAA=
            """;

        var config = WgServerConfig.Parse(interfaceOnly);

        Assert.Empty(config.Peers);
        Assert.Equal("10.0.0.1/24", config.Interface.Address);
    }

    [Fact]
    public void RemovePeer_RemovesSection()
    {
        var config = WgServerConfig.Parse(SampleConfig);

        Assert.True(config.RemovePeer("peer_pc1"));
        Assert.Equal(2, config.Peers.Count);
        Assert.Null(config.FindPeerByName("peer_pc1"));
    }

    [Fact]
    public void RoundTrip_PreservesStructure()
    {
        var config = WgServerConfig.Parse(SampleConfig);
        var roundTrip = WgServerConfig.Parse(config.ToConfigString());

        Assert.Equal(config.Peers.Count, roundTrip.Peers.Count);
        Assert.Equal(config.Interface.Address, roundTrip.Interface.Address);
        Assert.Equal(config.Peers[0].Name, roundTrip.Peers[0].Name);
        Assert.Equal(config.Peers[2].Enabled, roundTrip.Peers[2].Enabled);
    }
}
