namespace WgConfig.Exceptions;

/// <summary>
/// Исключение, возникающее при попытке назначить IP-адрес, уже занятый другим Peer.
/// </summary>
public sealed class PeerIpConflictException : Exception
{
    /// <summary>
    /// Создаёт исключение о конфликте IP-адресов между Peer.
    /// </summary>
    /// <param name="allowedIps">Запрашиваемый диапазон AllowedIPs.</param>
    /// <param name="conflictingPeerName">Имя Peer, с которым обнаружено пересечение.</param>
    public PeerIpConflictException(string allowedIps, string conflictingPeerName)
        : base($"IP-адрес '{allowedIps}' пересекается с Peer '{conflictingPeerName}'.")
    {
        AllowedIps = allowedIps;
        ConflictingPeerName = conflictingPeerName;
    }

    /// <summary>
    /// Запрашиваемый диапазон AllowedIPs.
    /// </summary>
    public string AllowedIps { get; }

    /// <summary>
    /// Имя Peer, с которым обнаружено пересечение IP-адресов.
    /// </summary>
    public string ConflictingPeerName { get; }
}
