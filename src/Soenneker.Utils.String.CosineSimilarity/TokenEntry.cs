namespace Soenneker.Utils.String.CosineSimilarity;

internal struct TokenEntry
{
    internal int Hash;
    internal int Start;
    internal int Length;
    internal (int First, int Second) Value;
}
