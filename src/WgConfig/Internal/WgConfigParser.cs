namespace WgConfig.Internal;

internal static class WgConfigParser
{
    internal static ConfigDocument Parse(string content)
    {
        var document = new ConfigDocument();
        var rawLines = SplitLines(content);
        ConfigSection? currentSection = null;
        var sectionLines = new List<ConfigLine>();

        void FlushSection()
        {
            if (currentSection is null)
                return;

            currentSection.Lines.AddRange(sectionLines);
            if (string.Equals(currentSection.SectionName, "Interface", StringComparison.OrdinalIgnoreCase))
                document.Interface.Lines.AddRange(currentSection.Lines);
            else if (string.Equals(currentSection.SectionName, "Peer", StringComparison.OrdinalIgnoreCase))
                document.Peers.Add(currentSection);

            currentSection = null;
            sectionLines.Clear();
        }

        for (var index = 0; index < rawLines.Length; index++)
        {
            var line = new ConfigLine(rawLines[index], index);
            if (line.Kind == ConfigLineKind.SectionHeader)
            {
                FlushSection();
                currentSection = new ConfigSection(line.SectionName!);
                sectionLines.Add(line);
                continue;
            }

            if (currentSection is null)
            {
                document.PreambleLines.Add(line);
                continue;
            }

            sectionLines.Add(line);
        }

        FlushSection();
        NormalizePeerNames(document);
        return document;
    }

    private static void NormalizePeerNames(ConfigDocument document)
    {
        var usedNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var peer in document.Peers)
        {
            var nameLine = peer.Lines.FirstOrDefault(line => line.IsPeerNameComment);
            string name;

            if (nameLine?.PeerName is { Length: > 0 } existingName)
            {
                name = existingName.Length > PeerNameGeneratorLengthLimit
                    ? existingName[..PeerNameGeneratorLengthLimit]
                    : existingName;

                if (!usedNames.Add(name))
                    name = GenerateUniqueName(usedNames);
            }
            else
            {
                name = GenerateUniqueName(usedNames);
                document.EnsurePeerNameLine(peer, name);
            }

            usedNames.Add(name);
        }
    }

    private const int PeerNameGeneratorLengthLimit = 32;

    private static string GenerateUniqueName(HashSet<string> usedNames)
    {
        var name = PeerNameGenerator.GenerateUniqueName(usedNames);
        usedNames.Add(name);
        return name;
    }

    private static string[] SplitLines(string content)
    {
        if (string.IsNullOrEmpty(content))
            return [];

        return content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }
}
