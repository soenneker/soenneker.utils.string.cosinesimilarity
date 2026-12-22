using System.Diagnostics.Contracts;
using System;
using System.Runtime.CompilerServices;

namespace Soenneker.Utils.String.CosineSimilarity;

/// <summary>
/// A utility library for comparing strings via Cosine Similarity
/// </summary>
public static class CosineSimilarityStringUtil
{
    /// <summary>
    /// Calculates the similarity percentage between two strings via Cosine Similarity
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>The similarity percentage between the two strings.</returns>
    [Pure]
    public static double CalculateSimilarityPercentage(string s1, string s2)
    {
        double similarity = CalculateSimilarity(s1, s2);
        return similarity * 100;
    }

    /// <summary>
    /// Calculates the similarity score between two strings via Cosine Similarity
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>The similarity score between the two strings.</returns>
    [Pure]
    public static double CalculateSimilarity(string s1, string s2)
    {
        if (s1 == s2)
            return 1;

        ReadOnlySpan<char> first = s1.AsSpan().Trim();
        ReadOnlySpan<char> second = s2.AsSpan().Trim();
        if (first.IsEmpty || second.IsEmpty)
            return 0;

        if (IsSingleWord(first) && IsSingleWord(second))
            return first.Equals(second, StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        var counts = new TokenMap(first, second, stackalloc TokenEntry[32]);
        try
        {
            int start = 0;
            double shared = 0;
            // Split only at a shared separator and keep all regrouped sums exact in a double.
            if (first.Length is >= 128 and <= (1 << 23) && second.Length is >= 128 and <= (1 << 23) && first[0] == second[0])
            {
                int prefix = first.CommonPrefixLength(second);
                if (prefix >= 128)
                {
                    start = first[..prefix].LastIndexOf(' ') + 1;
                    if (start > 0)
                        shared = Accumulate(first[..start], ref counts, false, out _, 0, true);
                }
            }

            if (first.Length <= (1 << 23) && second.Length <= (1 << 23) &&
                first.Length - start >= 128 && second.Length - start >= 128 && first[^1] == second[^1])
            {
                int suffix = SharedSuffix(first[start..], second[start..]);
                if (suffix > 0)
                {
                    shared += Accumulate(first, ref counts, false, out _, first.Length - suffix, true);
                    first = first[..^(suffix + 1)];
                    second = second[..^(suffix + 1)];
                }
            }

            double firstSquared = shared + Accumulate(first, ref counts, false, out double firstDot, start);
            double secondSquared = shared + Accumulate(second, ref counts, true, out double secondDot, start);
            double dotProduct = shared + firstDot + secondDot;

            return Math.Min(1, dotProduct / (Math.Sqrt(firstSquared) * Math.Sqrt(secondSquared)));
        }
        finally
        {
            counts.Release();
        }
    }

    private static bool IsSingleWord(ReadOnlySpan<char> text)
    {
        if (text.Length >= 32)
        {
            int first = text.IndexOfAnyExceptInRange('!', '~');
            if (first < 0)
                return true;

            text = text[first..];
        }

        foreach (char character in text)
            if (char.IsWhiteSpace(character))
                return false;

        return true;
    }

    // Compare whole blocks from the end, then split at a shared separator so partial words stay in the middle.
    private static int SharedSuffix(ReadOnlySpan<char> first, ReadOnlySpan<char> second)
    {
        const int block = 128;
        int limit = Math.Min(first.Length, second.Length);
        int length = 0;
        while (limit - length >= block &&
               first.Slice(first.Length - length - block, block).SequenceEqual(second.Slice(second.Length - length - block, block)))
            length += block;

        if (length == 0)
            return 0;

        int separator = first[^length..].IndexOf(' ');
        return separator < 0 ? 0 : length - separator - 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static double Accumulate(ReadOnlySpan<char> span, ref TokenMap counts,
        bool second, out double dotProduct, int index, bool shared = false)
    {
        double squared = 0;
        dotProduct = 0;

        while (index < span.Length)
        {
            while (index < span.Length && char.IsWhiteSpace(span[index]))
            {
                index++;
                if (index < span.Length && span[index] == ' ')
                {
                    int skip = span[index..].IndexOfAnyExcept(' ');
                    index = skip < 0 ? span.Length : index + skip;
                }
            }

            if (index == span.Length)
                break;

            int start = index;
            if (span.Length - start >= 32)
            {
                int end = span[start..].IndexOfAnyExceptInRange('!', '~');
                index = end < 0 ? span.Length : start + end;
            }

            while (index < span.Length && !char.IsWhiteSpace(span[index]))
                index++;

            ReadOnlySpan<char> word = span[start..index];
            ref var pair = ref counts.GetOrAdd(word, start, second);
            if (second)
                dotProduct += pair.First;

            // Incrementing a frequency from n to n+1 adds 2n+1 to its squared magnitude.
            ref int count = ref (second ? ref pair.Second : ref pair.First);
            int before = count;
            squared += 2d * count + 1;
            count++;

            // Match adjacent words even when their whitespace separators differ.
            while (span.Length - index > word.Length && span[index + word.Length] == word[^1])
            {
                int end = index + 1 + word.Length;
                if ((end < span.Length && !char.IsWhiteSpace(span[end])) || !span.Slice(index + 1, word.Length).SequenceEqual(word))
                    break;

                index = end;
                if (second)
                    dotProduct += pair.First;

                squared += 2d * count + 1;
                count++;

                // After three copies, batch only if sums remain exact in a double.
                // At most 2^22 words here and 2^30 on the other side bound the dot product by 2^52.
                // Only count complete word + separator pairs, leaving the final word for the loop.
                if (index - start > 2 * word.Length + 1 && span.Length - index >= 32 && span.Length <= (1 << 23))
                {
                    int stride = word.Length + 1;
                    ReadOnlySpan<char> tail = span[(index + 1)..];
                    int repeats = tail.CommonPrefixLength(span[(index + 1 - stride)..]) / stride;
                    if (repeats != 0)
                    {
                        index += repeats * stride;
                        if (second)
                            dotProduct += (double)repeats * pair.First;
                        squared += repeats * (2d * count + repeats);
                        count += repeats;
                    }
                }
            }

            // Shared frequencies seed both vectors. Each tail then contributes against the other side.
            if (shared)
                pair.Second = pair.First;
            else if (!second && pair.Second != 0)
                dotProduct += (double)(count - before) * pair.Second;
        }

        return squared;
    }
}
