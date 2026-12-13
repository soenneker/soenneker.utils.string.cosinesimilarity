using System;
using System.Collections.Generic;

namespace Soenneker.Utils.String.CosineSimilarity;

internal sealed class TokenComparer : IEqualityComparer<ReadOnlyMemory<char>>
{
    internal static readonly TokenComparer Instance = new();

    public bool Equals(ReadOnlyMemory<char> x, ReadOnlyMemory<char> y) =>
        x.Span.Equals(y.Span, StringComparison.OrdinalIgnoreCase);

    public int GetHashCode(ReadOnlyMemory<char> token) =>
        string.GetHashCode(token.Span, StringComparison.OrdinalIgnoreCase);
}
