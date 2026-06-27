using System.Net;
using System.Net.Sockets;

namespace WgConfig.Internal;

internal static class IpAddressHelper
{
    internal readonly record struct IpNetwork(IPAddress Address, int PrefixLength);

    internal static bool TryParseCidr(string cidr, out IpNetwork network)
    {
        network = default;
        if (string.IsNullOrWhiteSpace(cidr))
            return false;

        var parts = cidr.Trim().Split('/', 2);
        if (!IPAddress.TryParse(parts[0].Trim(), out var address))
            return false;

        address = Normalize(address);
        var prefixLength = parts.Length == 2 && int.TryParse(parts[1].Trim(), out var parsed)
            ? parsed
            : (address.AddressFamily == AddressFamily.InterNetworkV6 ? 128 : 32);

        if (prefixLength < 0 || prefixLength > (address.AddressFamily == AddressFamily.InterNetworkV6 ? 128 : 32))
            return false;

        network = new IpNetwork(address, prefixLength);
        return true;
    }

    internal static bool NetworksOverlap(IpNetwork left, IpNetwork right)
    {
        if (left.Address.AddressFamily != right.Address.AddressFamily)
            return false;

        var commonPrefix = Math.Min(left.PrefixLength, right.PrefixLength);
        return GetNetworkBytes(left.Address, commonPrefix)
            .SequenceEqual(GetNetworkBytes(right.Address, commonPrefix));
    }

    internal static bool ConflictsWithAny(string allowedIps, IEnumerable<string> existingAllowedIps)
    {
        if (!TryParseCidr(allowedIps, out var candidate))
            return false;

        return existingAllowedIps.Any(existing =>
            TryParseCidr(existing, out var existingNetwork) && NetworksOverlap(candidate, existingNetwork));
    }

    internal static string? FindConflictingPeer(string allowedIps, IEnumerable<(string Name, string AllowedIps)> peers)
    {
        foreach (var (name, peerAllowedIps) in peers)
        {
            if (ConflictsWithAny(allowedIps, [peerAllowedIps]))
                return name;
        }

        return null;
    }

    internal static string GetNextAllowedIp(IEnumerable<string> existingAllowedIps, string? interfaceAddress)
    {
        var maxValue = existingAllowedIps
            .Select(allowedIps => TryParseCidr(allowedIps, out var network) ? ToUInt32(network.Address) : (uint?)null)
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .DefaultIfEmpty(0u)
            .Max();

        if (maxValue == 0)
        {
            if (!string.IsNullOrWhiteSpace(interfaceAddress) &&
                TryParseCidr(interfaceAddress, out var interfaceNetwork) &&
                interfaceNetwork.Address.AddressFamily == AddressFamily.InterNetwork)
            {
                maxValue = ToUInt32(interfaceNetwork.Address);
            }
            else
            {
                maxValue = IPAddress.Parse("10.0.0.1").GetAddressBytes().Reverse().Aggregate(0u, (current, octet) => (current << 8) | octet);
            }
        }

        var next = maxValue + 1;
        var bytes = new[]
        {
            (byte)(next >> 24),
            (byte)(next >> 16),
            (byte)(next >> 8),
            (byte)next
        };

        return $"{new IPAddress(bytes)}/32";
    }

    private static IPAddress Normalize(IPAddress address)
    {
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
            return address.MapToIPv6();

        return address.MapToIPv4();
    }

    private static byte[] GetNetworkBytes(IPAddress address, int prefixLength)
    {
        var bytes = address.GetAddressBytes();
        var totalBits = bytes.Length * 8;
        var result = new byte[bytes.Length];

        for (var bitIndex = 0; bitIndex < totalBits; bitIndex++)
        {
            if (bitIndex < prefixLength)
            {
                var byteIndex = bitIndex / 8;
                var bitOffset = 7 - (bitIndex % 8);
                result[byteIndex] |= (byte)(bytes[byteIndex] & (1 << bitOffset));
            }
        }

        return result;
    }

    private static uint ToUInt32(IPAddress address)
    {
        var bytes = address.MapToIPv4().GetAddressBytes();
        return (uint)bytes[0] << 24 | (uint)bytes[1] << 16 | (uint)bytes[2] << 8 | bytes[3];
    }
}
