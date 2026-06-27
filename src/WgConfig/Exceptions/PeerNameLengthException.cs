namespace WgConfig.Exceptions;

/// <summary>
/// Исключение, возникающее при превышении допустимой длины имени Peer.
/// </summary>
public sealed class PeerNameLengthException : Exception
{
    /// <summary>
    /// Максимально допустимая длина имени Peer.
    /// </summary>
    public const int MaxLength = 32;

    /// <summary>
    /// Создаёт исключение о превышении длины имени Peer.
    /// </summary>
    /// <param name="name">Недопустимое имя Peer.</param>
    public PeerNameLengthException(string name)
        : base($"Имя Peer '{name}' превышает максимальную длину {MaxLength} символов.")
    {
        Name = name;
    }

    /// <summary>
    /// Недопустимое имя Peer.
    /// </summary>
    public string Name { get; }
}
