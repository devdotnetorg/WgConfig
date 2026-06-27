using WgConfig.Internal;

namespace WgConfig;

/// <summary>
/// Представляет секцию [Peer] конфигурационного файла WireGuard.
/// </summary>
public sealed class WgPeerSection
{
    internal WgPeerSection(ConfigDocument document, ConfigSection section)
    {
        Document = document;
        Section = section;
    }

    internal ConfigDocument Document { get; }

    internal ConfigSection Section { get; }

    /// <summary>
    /// Название секции [Peer], хранящееся в комментарии "# Name = ...".
    /// </summary>
    public string Name
    {
        get => Document.GetPeerName(Section);
        set
        {
            Document.ValidatePeerName(value);
            Document.EnsurePeerNameLine(Section, value);
        }
    }

    /// <summary>
    /// Признак активности секции [Peer]. false означает, что секция отключена префиксом "#!".
    /// </summary>
    public bool Enabled
    {
        get => !Section.IsDisabled;
        set => Section.SetDisabled(!value);
    }

    /// <summary>
    /// Публичный ключ Peer (атрибут PublicKey).
    /// </summary>
    public string? PublicKey
    {
        get => GetAttribute("PublicKey");
        set => SetOrRemoveAttribute("PublicKey", value);
    }

    /// <summary>
    /// Предварительно разделяемый ключ Peer (атрибут PresharedKey).
    /// </summary>
    public string? PresharedKey
    {
        get => GetAttribute("PresharedKey");
        set => SetOrRemoveAttribute("PresharedKey", value);
    }

    /// <summary>
    /// Разрешённые IP-адреса Peer (атрибут AllowedIPs).
    /// </summary>
    public string? AllowedIPs
    {
        get => GetAttribute("AllowedIPs");
        set => SetOrRemoveAttribute("AllowedIPs", value);
    }

    /// <summary>
    /// Возвращает значение атрибута секции [Peer].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <returns>Значение атрибута или null, если атрибут отсутствует.</returns>
    public string? GetAttribute(string key) => Section.GetValue(key);

    /// <summary>
    /// Проверяет наличие атрибута в секции [Peer].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <returns>true, если атрибут присутствует; иначе false.</returns>
    public bool HasAttribute(string key) => Section.HasAttribute(key);

    /// <summary>
    /// Устанавливает значение существующего атрибута секции [Peer].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <param name="value">Новое значение атрибута.</param>
    public void SetAttribute(string key, string value) => Section.SetValue(key, value);

    /// <summary>
    /// Добавляет новый атрибут в секцию [Peer].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <param name="value">Значение атрибута.</param>
    public void AddAttribute(string key, string value) => Section.AddAttribute(key, value, Section.IsDisabled);

    /// <summary>
    /// Удаляет атрибут из секции [Peer].
    /// </summary>
    /// <param name="key">Имя удаляемого атрибута.</param>
    public void RemoveAttribute(string key) => Section.RemoveAttribute(key);

    private void SetOrRemoveAttribute(string key, string? value)
    {
        if (value is null)
            RemoveAttribute(key);
        else if (HasAttribute(key))
            SetAttribute(key, value);
        else
            AddAttribute(key, value);
    }
}
