using System.Xml.Linq;
using WgConfig.Exceptions;
using WgConfig.Internal;

namespace WgConfig;

/// <summary>
/// Представляет конфигурационный файл WireGuard сервера с секцией [Interface] и несколькими [Peer].
/// </summary>
public sealed class WgServerConfig
{
    private readonly List<WgPeerSection> _peers = [];

    private WgServerConfig(ConfigDocument document)
    {
        Document = document;
        Interface = new WgInterfaceSection(document.Interface);
        _peers.AddRange(document.Peers.Select(peer => new WgPeerSection(document, peer)));
    }

    internal ConfigDocument Document { get; }

    /// <summary>
    /// Секция [Interface] конфигурационного файла.
    /// </summary>
    public WgInterfaceSection Interface { get; }

    /// <summary>
    /// Список секций [Peer] конфигурационного файла.
    /// </summary>
    public IReadOnlyList<WgPeerSection> Peers => _peers;

    /// <summary>
    /// Загружает конфигурационный файл WireGuard с диска.
    /// </summary>
    /// <param name="path">Путь к файлу конфигурации.</param>
    /// <returns>Объект конфигурации WireGuard.</returns>
    public static WgServerConfig Load(string path)
    {
        var content = File.ReadAllText(path);
        return Parse(content);
    }

    /// <summary>
    /// Разбирает текст конфигурационного файла WireGuard.
    /// </summary>
    /// <param name="content">Содержимое конфигурационного файла.</param>
    /// <returns>Объект конфигурации WireGuard.</returns>
    public static WgServerConfig Parse(string content) =>
        new(WgConfigParser.Parse(content));

    /// <summary>
    /// Сохраняет конфигурацию WireGuard в файл.
    /// </summary>
    /// <param name="path">Путь к файлу конфигурации.</param>
    public void Save(string path) => File.WriteAllText(path, ToConfigString());

    /// <summary>
    /// Возвращает текст конфигурационного файла WireGuard.
    /// </summary>
    /// <returns>Сериализованное содержимое конфигурации.</returns>
    public string ToConfigString() => Document.Serialize();

    /// <summary>
    /// Находит секцию [Peer] по уникальному названию.
    /// </summary>
    /// <param name="name">Название Peer.</param>
    /// <returns>Найденная секция [Peer] или null.</returns>
    public WgPeerSection? FindPeerByName(string name) =>
        _peers.FirstOrDefault(peer => string.Equals(peer.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// Добавляет новую секцию [Peer] с автоматически назначенным AllowedIPs.
    /// </summary>
    /// <param name="name">Уникальное название Peer. Если не указано, генерируется автоматически.</param>
    /// <returns>Созданная секция [Peer].</returns>
    public (WgPeerSection, string) AddPeer(string? name = null)
    {
        var peerName = ResolvePeerName(name);
        var allowedIps = IpAddressHelper.GetNextAllowedIp(
            GetAllAllowedIps(),
            Interface.Address);

        return CreatePeer(peerName, allowedIps);
    }

    /// <summary>
    /// Добавляет новую секцию [Peer] с указанным AllowedIPs.
    /// </summary>
    /// <param name="name">Уникальное название Peer. Если не указано, генерируется автоматически.</param>
    /// <param name="allowedIps">Значение атрибута AllowedIPs.</param>
    /// <returns>Созданная секция [Peer].</returns>
    public (WgPeerSection, string) AddPeer(string? name, string allowedIps)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(allowedIps);
        var peerName = ResolvePeerName(name);
        return CreatePeer(peerName, allowedIps.Trim());
    }

    /// <summary>
    /// Удаляет секцию [Peer] по индексу.
    /// </summary>
    /// <param name="index">Индекс удаляемого Peer.</param>
    /// <returns>true, если Peer был удалён; иначе false.</returns>
    public bool RemovePeer(int index)
    {
        if (index>this.Peers.Count-1) return false;

        var peer = _peers[index];

        RemovePeer(peer);
        return true;
    }

    /// <summary>
    /// Удаляет секцию [Peer] по названию.
    /// </summary>
    /// <param name="name">Название удаляемого Peer.</param>
    /// <returns>true, если Peer был удалён; иначе false.</returns>
    public bool RemovePeer(string name)
    {
        var peer = FindPeerByName(name);
        if (peer is null)
            return false;

        RemovePeer(peer);
        return true;
    }

    /// <summary>
    /// Удаляет указанную секцию [Peer].
    /// </summary>
    /// <param name="peer">Удаляемая секция [Peer].</param>
    public void RemovePeer(WgPeerSection peer)
    {
        ArgumentNullException.ThrowIfNull(peer);
        Document.Peers.Remove(peer.Section);
        _peers.Remove(peer);
    }

    private (WgPeerSection, string) CreatePeer(string peerName, string allowedIps)
    {
        EnsureUniquePeerName(peerName);
        EnsureAllowedIpsAvailable(allowedIps, excludePeer: null);

        var (privateKey, publicKey) = WgKeyGenerator.GenerateKeyPair();
        var presharedKey = WgKeyGenerator.GeneratePresharedKey();

        var section = new ConfigSection("Peer")
        {
            Lines =
            {
                ConfigLine.CreateSectionHeader("Peer", disabled: false),
                ConfigLine.CreatePeerNameComment(peerName, disabled: false),
                ConfigLine.CreateKeyValue("PublicKey", publicKey, disabled: false),
                ConfigLine.CreateKeyValue("PresharedKey", presharedKey, disabled: false),
                ConfigLine.CreateKeyValue("AllowedIPs", allowedIps, disabled: false)
            }
        };

        Document.Peers.Add(section);
        var peer = new WgPeerSection(Document, section);
        _peers.Add(peer);
        return (peer, privateKey);
    }

    private string ResolvePeerName(string? name)
    {
        var peerName = string.IsNullOrWhiteSpace(name)
            ? PeerNameGenerator.GenerateUniqueName(Document.GetAllPeerNames())
            : name.Trim();

        Document.ValidatePeerName(peerName);
        return peerName;
    }

    private void EnsureUniquePeerName(string name)
    {
        if (FindPeerByName(name) is not null)
            throw new DuplicatePeerNameException(name);
    }

    private void EnsureAllowedIpsAvailable(string allowedIps, WgPeerSection? excludePeer)
    {
        var peers = _peers
            .Where(peer => peer != excludePeer)
            .Select(peer => (peer.Name, AllowedIps: peer.AllowedIPs ?? string.Empty))
            .Where(peer => !string.IsNullOrWhiteSpace(peer.AllowedIps));

        var conflict = IpAddressHelper.FindConflictingPeer(allowedIps, peers);
        if (conflict is not null)
            throw new PeerIpConflictException(allowedIps, conflict);
    }

    private IEnumerable<string> GetAllAllowedIps() =>
        _peers.Select(peer => peer.AllowedIPs).Where(value => !string.IsNullOrWhiteSpace(value)).Cast<string>();
}
