using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Soenneker.Utils.String.CosineSimilarity;

internal ref struct TokenMap
{
    // Retain at most one small, empty table per worker. A large comparison
    // must not permanently size the worker's cache for its largest input.
    [ThreadStatic]
    private static Dictionary<ReadOnlyMemory<char>, (int First, int Second)>? _spare;

    private TokenBuffer _buffer;
    private int _count;
    private readonly Dictionary<ReadOnlyMemory<char>, (int First, int Second)>? _dictionary;

    internal TokenMap(long combinedLength)
    {
        if (combinedLength <= 32)
            return;

        _dictionary = _spare ?? new Dictionary<ReadOnlyMemory<char>, (int First, int Second)>(7, TokenComparer.Instance);
        _spare = null;
    }

    internal readonly void Release()
    {
        if (_dictionary is null || _dictionary.EnsureCapacity(0) > 256)
            return;

        _dictionary.Clear();
        _spare = _dictionary;
    }

    [UnscopedRef]
    internal ref (int First, int Second) GetOrAdd(ReadOnlyMemory<char> word)
    {
        if (_dictionary is not null)
            return ref CollectionsMarshal.GetValueRefOrAddDefault(_dictionary, word, out _);

        for (var i = 0; i < _count; i++)
        {
            if (TokenComparer.Instance.Equals(_buffer[i].Key, word))
                return ref _buffer[i].Value;
        }

        _buffer[_count].Key = word;
        return ref _buffer[_count++].Value;
    }
}
