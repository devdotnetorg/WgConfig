using WgConfig.Internal;

namespace WgConfig;

/// <summary>
/// Представляет секцию [Interface] конфигурационного файла WireGuard.
/// </summary>
public sealed class WgInterfaceSection
{
    internal WgInterfaceSection(ConfigSection section)
    {
        Section = section;
    }

    internal ConfigSection Section { get; }

    /// <summary>
    /// Возвращает значение атрибута секции [Interface].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <returns>Значение атрибута или null, если атрибут отсутствует.</returns>
    public string? GetAttribute(string key) => Section.GetValue(key);

    /// <summary>
    /// Проверяет наличие атрибута в секции [Interface].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <returns>true, если атрибут присутствует; иначе false.</returns>
    public bool HasAttribute(string key) => Section.HasAttribute(key);

    /// <summary>
    /// Устанавливает значение существующего атрибута секции [Interface].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <param name="value">Новое значение атрибута.</param>
    public void SetAttribute(string key, string value) => Section.SetValue(key, value);

    /// <summary>
    /// Добавляет новый атрибут в секцию [Interface].
    /// </summary>
    /// <param name="key">Имя атрибута.</param>
    /// <param name="value">Значение атрибута.</param>
    public void AddAttribute(string key, string value) => Section.AddAttribute(key, value, disabled: false);

    /// <summary>
    /// Удаляет атрибут из секции [Interface].
    /// </summary>
    /// <param name="key">Имя удаляемого атрибута.</param>
    public void RemoveAttribute(string key) => Section.RemoveAttribute(key);

    /// <summary>
    /// Адрес интерфейса WireGuard (атрибут Address).
    /// </summary>
    public string? Address
    {
        get => GetAttribute("Address");
        set
        {
            if (value is null)
                RemoveAttribute("Address");
            else if (HasAttribute("Address"))
                SetAttribute("Address", value);
            else
                AddAttribute("Address", value);
        }
    }

    /// <summary>
    /// Порт прослушивания WireGuard (атрибут ListenPort).
    /// </summary>
    public string? ListenPort
    {
        get => GetAttribute("ListenPort");
        set
        {
            if (value is null)
                RemoveAttribute("ListenPort");
            else if (HasAttribute("ListenPort"))
                SetAttribute("ListenPort", value);
            else
                AddAttribute("ListenPort", value);
        }
    }

    /// <summary>
    /// Приватный ключ сервера (атрибут PrivateKey).
    /// </summary>
    public string? PrivateKey
    {
        get => GetAttribute("PrivateKey");
        set
        {
            if (value is null)
                RemoveAttribute("PrivateKey");
            else if (HasAttribute("PrivateKey"))
                SetAttribute("PrivateKey", value);
            else
                AddAttribute("PrivateKey", value);
        }
    }
}
