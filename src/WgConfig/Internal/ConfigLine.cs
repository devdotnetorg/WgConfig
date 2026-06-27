using System.Text.RegularExpressions;

namespace WgConfig.Internal;

internal enum ConfigLineKind
{
    Blank,
    Comment,
    SectionHeader,
    KeyValue,
    Other
}

internal sealed partial class ConfigLine
{
    private static readonly Regex NameCommentRegex = NameCommentPattern();
    private static readonly Regex KeyValueRegex = KeyValuePattern();
    private static readonly Regex SectionHeaderRegex = SectionHeaderPattern();

    internal ConfigLine(string rawText, int lineIndex)
    {
        RawText = rawText;
        LineIndex = lineIndex;
        RefreshMetadata();
    }

    internal string RawText { get; private set; }

    internal int LineIndex { get; set; }

    internal ConfigLineKind Kind { get; private set; }

    internal bool IsDisabled { get; private set; }

    internal string? SectionName { get; private set; }

    internal string? Key { get; private set; }

    internal string? Value { get; private set; }

    internal bool IsPeerNameComment { get; private set; }

    internal string? PeerName { get; private set; }

    internal void SetRawText(string rawText)
    {
        RawText = rawText;
        RefreshMetadata();
    }

    internal void SetDisabled(bool disabled)
    {
        if (disabled == IsDisabled)
            return;

        if (IsPeerNameComment && PeerName is not null)
        {
            var leadingWhitespace = GetLeadingWhitespace(RawText);
            var prefix = disabled ? "#! " : "# ";
            RawText = $"{leadingWhitespace}{prefix}Name = {PeerName}";
            RefreshMetadata();
            return;
        }

        if (disabled)
        {
            var leadingWhitespace = GetLeadingWhitespace(RawText);
            var content = RawText[leadingWhitespace.Length..];
            if (content.StartsWith('#'))
            {
                RawText = $"{leadingWhitespace}#! {content.TrimStart('#').TrimStart()}";
            }
            else
            {
                RawText = $"{leadingWhitespace}#! {content}";
            }
        }
        else
        {
            var leadingWhitespace = GetLeadingWhitespace(RawText);
            var content = RawText[leadingWhitespace.Length..];
            if (content.StartsWith("#!", StringComparison.Ordinal))
            {
                var uncommented = content[2..].TrimStart();
                RawText = string.IsNullOrEmpty(uncommented)
                    ? leadingWhitespace
                    : $"{leadingWhitespace}{uncommented}";
            }
        }

        RefreshMetadata();
    }

    internal void SetKeyValue(string key, string value)
    {
        var leadingWhitespace = GetLeadingWhitespace(RawText);
        var content = RawText[leadingWhitespace.Length..];
        var disablePrefix = string.Empty;

        if (content.StartsWith("#!", StringComparison.Ordinal))
        {
            disablePrefix = "#! ";
            content = content[2..].TrimStart();
        }

        var separator = " = ";
        var equalsIndex = content.IndexOf('=');
        if (equalsIndex >= 0)
        {
            separator = content[..(equalsIndex + 1)];
            if (!separator.EndsWith(' '))
                separator += " ";
        }

        RawText = $"{leadingWhitespace}{disablePrefix}{key}{separator}{value}";
        RefreshMetadata();
    }

    internal void SetPeerName(string name)
    {
        var leadingWhitespace = GetLeadingWhitespace(RawText);
        var disablePrefix = IsDisabled ? "#! " : "# ";
        RawText = $"{leadingWhitespace}{disablePrefix}Name = {name}";
        RefreshMetadata();
    }

    internal static ConfigLine CreatePeerNameComment(string name, bool disabled)
    {
        var prefix = disabled ? "#! " : "# ";
        return new ConfigLine($"{prefix}Name = {name}", -1);
    }

    internal static ConfigLine CreateSectionHeader(string sectionName, bool disabled)
    {
        var prefix = disabled ? "#! " : string.Empty;
        return new ConfigLine($"{prefix}[{sectionName}]", -1);
    }

    internal static ConfigLine CreateKeyValue(string key, string value, bool disabled)
    {
        var prefix = disabled ? "#! " : string.Empty;
        return new ConfigLine($"{prefix}{key} = {value}", -1);
    }

    private void RefreshMetadata()
    {
        IsDisabled = false;
        SectionName = null;
        Key = null;
        Value = null;
        IsPeerNameComment = false;
        PeerName = null;
        Kind = ConfigLineKind.Other;

        if (string.IsNullOrWhiteSpace(RawText))
        {
            Kind = ConfigLineKind.Blank;
            return;
        }

        var leadingWhitespace = GetLeadingWhitespace(RawText);
        var content = RawText[leadingWhitespace.Length..];

        if (content.StartsWith("#!", StringComparison.Ordinal))
        {
            IsDisabled = true;
            content = content[2..].TrimStart();
        }

        if (content.StartsWith('#'))
        {
            Kind = ConfigLineKind.Comment;
            var nameMatch = NameCommentRegex.Match(content);
            if (nameMatch.Success)
            {
                IsPeerNameComment = true;
                PeerName = nameMatch.Groups["name"].Value.Trim();
            }

            return;
        }

        var sectionMatch = SectionHeaderRegex.Match(content);
        if (sectionMatch.Success)
        {
            Kind = ConfigLineKind.SectionHeader;
            SectionName = sectionMatch.Groups["section"].Value;
            return;
        }

        var keyValueMatch = KeyValueRegex.Match(content);
        if (keyValueMatch.Success)
        {
            Key = keyValueMatch.Groups["key"].Value.Trim();
            Value = keyValueMatch.Groups["value"].Value.Trim();

            if (IsDisabled && string.Equals(Key, "Name", StringComparison.OrdinalIgnoreCase))
            {
                Kind = ConfigLineKind.Comment;
                IsPeerNameComment = true;
                PeerName = Value;
                return;
            }

            Kind = ConfigLineKind.KeyValue;
            return;
        }

        Kind = ConfigLineKind.Other;
    }

    private static string GetLeadingWhitespace(string text)
    {
        var index = 0;
        while (index < text.Length && char.IsWhiteSpace(text[index]) && text[index] != '\n' && text[index] != '\r')
            index++;

        return text[..index];
    }

    [GeneratedRegex(@"^#\s*Name\s*=\s*(?<name>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex NameCommentPattern();

    [GeneratedRegex(@"^(?<key>[^=]+?)\s*=\s*(?<value>.*)$")]
    private static partial Regex KeyValuePattern();

    [GeneratedRegex(@"^\[(?<section>[^\]]+)\]$")]
    private static partial Regex SectionHeaderPattern();
}
