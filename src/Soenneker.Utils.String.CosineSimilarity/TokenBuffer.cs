using System;
using System.Runtime.CompilerServices;

namespace Soenneker.Utils.String.CosineSimilarity;

// Across two strings, 32 characters allow at most 17 nonempty words
// (one separator between words per string) and one distinct empty token.
[InlineArray(18)]
internal struct TokenBuffer
{
    private (ReadOnlyMemory<char> Key, (int First, int Second) Value) _first;
}
