namespace WgConfig.Exceptions;

/// <summary>
/// Исключение, возникающее при попытке использовать уже занятое имя Peer.
/// </summary>
public sealed class DuplicatePeerNameException : Exception
{
    /// <summary>
    /// Создаёт исключение о дублировании имени Peer.
    /// </summary>
    /// <param name="name">Конфликтующее имя Peer.</param>
    public DuplicatePeerNameException(string name)
        : base($"Имя Peer '{name}' уже используется.")
    {
        Name = name;
    }

    /// <summary>
    /// Конфликтующее имя Peer.
    /// </summary>
    public string Name { get; }
}
