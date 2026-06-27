using WgConfig.Exceptions;

namespace WgConfig.Internal;

internal sealed class ConfigDocument
{
    internal List<ConfigLine> PreambleLines { get; } = [];

    internal ConfigSection Interface { get; } = new("Interface");

    internal List<ConfigSection> Peers { get; } = [];

    internal string Serialize()
    {
        var lines = new List<string>();
        lines.AddRange(PreambleLines.Select(line => line.RawText));
        AppendSection(lines, Interface);

        foreach (var peer in Peers)
            AppendSection(lines, peer);

        return string.Join(Environment.NewLine, lines);
    }

    internal IEnumerable<string> GetAllPeerNames() =>
        Peers.Select(GetPeerName).Where(name => !string.IsNullOrWhiteSpace(name)).Cast<string>();

    internal string GetPeerName(ConfigSection peer)
    {
        var nameLine = peer.Lines.FirstOrDefault(line => line.IsPeerNameComment);
        if (nameLine?.PeerName is { Length: > 0 } existingName)
            return existingName;

        var generated = PeerNameGenerator.GenerateUniqueName(GetAllPeerNames());
        EnsurePeerNameLine(peer, generated);
        return generated;
    }

    internal void EnsurePeerNameLine(ConfigSection peer, string name)
    {
        var nameLine = peer.Lines.FirstOrDefault(line => line.IsPeerNameComment);
        if (nameLine is null)
        {
            var headerIndex = peer.Lines.FindIndex(line => line.Kind == ConfigLineKind.SectionHeader);
            var insertIndex = headerIndex >= 0 ? headerIndex + 1 : 0;
            peer.Lines.Insert(insertIndex, ConfigLine.CreatePeerNameComment(name, peer.IsDisabled));
            return;
        }

        nameLine.SetPeerName(name);
    }

    internal void ValidatePeerName(string name)
    {
        if (name.Length > PeerNameLengthException.MaxLength)
            throw new PeerNameLengthException(name);
    }

    private static void AppendSection(List<string> lines, ConfigSection section)
    {
        foreach (var line in section.Lines)
            lines.Add(line.RawText);
    }
}
