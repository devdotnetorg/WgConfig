namespace WgConfig.Internal;

internal sealed class ConfigSection
{
    internal ConfigSection(string sectionName)
    {
        SectionName = sectionName;
    }

    internal string SectionName { get; }

    internal List<ConfigLine> Lines { get; } = [];

    internal bool IsDisabled =>
        Lines.FirstOrDefault(line => line.Kind == ConfigLineKind.SectionHeader)?.IsDisabled ?? false;

    internal void SetDisabled(bool disabled)
    {
        foreach (var line in Lines)
            line.SetDisabled(disabled);
    }

    internal string? GetValue(string key) =>
        Lines.FirstOrDefault(line => line.Kind == ConfigLineKind.KeyValue &&
                                     string.Equals(line.Key, key, StringComparison.OrdinalIgnoreCase))?.Value;

    internal ConfigLine? GetLine(string key) =>
        Lines.FirstOrDefault(line => line.Kind == ConfigLineKind.KeyValue &&
                                     string.Equals(line.Key, key, StringComparison.OrdinalIgnoreCase));

    internal void SetValue(string key, string value)
    {
        var line = GetLine(key);
        if (line is null)
            throw new InvalidOperationException($"Атрибут '{key}' не найден в секции [{SectionName}].");

        line.SetKeyValue(key, value);
    }

    internal void AddAttribute(string key, string value, bool disabled)
    {
        Lines.Add(ConfigLine.CreateKeyValue(key, value, disabled));
    }

    internal void RemoveAttribute(string key)
    {
        var line = GetLine(key);
        if (line is not null)
            Lines.Remove(line);
    }

    internal bool HasAttribute(string key) => GetLine(key) is not null;
}
