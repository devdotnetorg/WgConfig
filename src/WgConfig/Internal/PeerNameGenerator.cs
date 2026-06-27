namespace WgConfig.Internal;

internal static class PeerNameGenerator
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    internal static string GenerateUniqueName(IEnumerable<string> existingNames, int length = 6)
    {
        var existing = new HashSet<string>(existingNames, StringComparer.Ordinal);
        string name;
        do
        {
            name = Generate(length);
        } while (existing.Contains(name));

        return name;
    }

    private static string Generate(int length)
    {
        Span<char> buffer = stackalloc char[length];
        for (var i = 0; i < length; i++)
            buffer[i] = Alphabet[Random.Shared.Next(Alphabet.Length)];

        return new string(buffer);
    }
}
