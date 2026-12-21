using System;
using System.Buffers;

namespace Soenneker.Utils.String.CosineSimilarity;

internal ref struct TokenMap
{
    private readonly ReadOnlySpan<char> _first;
    private readonly ReadOnlySpan<char> _second;
    private Span<TokenEntry> _entries;
    private TokenEntry[]? _rented;
    private int _count;

    internal TokenMap(ReadOnlySpan<char> first, ReadOnlySpan<char> second, Span<TokenEntry> entries)
    {
        _first = first;
        _second = second;
        _entries = entries;
        entries.Clear();
    }

    internal readonly void Release()
    {
        if (_rented is not null)
            ArrayPool<TokenEntry>.Shared.Return(_rented);
    }

    internal ref (int First, int Second) GetOrAdd(ReadOnlySpan<char> word, int start, bool second)
    {
        // Zero marks an empty slot. Complemented offsets distinguish the second input, including offset zero.
        int hash = string.GetHashCode(word, StringComparison.OrdinalIgnoreCase) | int.MinValue;
        int mask = _entries.Length - 1;
        int slot = hash & mask;
        while (true)
        {
            ref TokenEntry entry = ref _entries[slot];
            if (entry.Hash == 0)
            {
                if (_count >= _entries.Length - (_entries.Length >> 2))
                {
                    Grow();
                    mask = _entries.Length - 1;
                    slot = hash & mask;
                    continue;
                }

                entry.Hash = hash;
                entry.Start = second ? ~start : start;
                entry.Length = word.Length;
                _count++;
                return ref entry.Value;
            }

            if (entry.Hash == hash && entry.Length == word.Length)
            {
                int offset = entry.Start;
                ReadOnlySpan<char> key = offset < 0 ? _second.Slice(~offset, word.Length) : _first.Slice(offset, word.Length);
                if (key.Equals(word, StringComparison.OrdinalIgnoreCase))
                    return ref entry.Value;
            }

            slot = (slot + 1) & mask;
        }
    }

    private void Grow()
    {
        int size = _entries.Length == 32 && (long)_first.Length + _second.Length >= 512
            ? 256
            : checked(_entries.Length * 2);
        TokenEntry[] next = ArrayPool<TokenEntry>.Shared.Rent(size);
        Span<TokenEntry> entries = next.AsSpan(0, size);
        entries.Clear();
        int mask = size - 1;
        foreach (ref readonly TokenEntry entry in _entries)
        {
            if (entry.Hash == 0)
                continue;

            int slot = entry.Hash & mask;
            while (entries[slot].Hash != 0)
                slot = (slot + 1) & mask;

            entries[slot] = entry;
        }

        Release();
        _entries = entries;
        _rented = next;
    }
}
