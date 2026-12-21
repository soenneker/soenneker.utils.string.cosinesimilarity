using System.Diagnostics.Contracts;
using System;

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
            double firstSquared = Accumulate(first, ref counts, false, out _);

            double secondSquared = Accumulate(second, ref counts, true, out double dotProduct);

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

    private static double Accumulate(ReadOnlySpan<char> span, ref TokenMap counts,
        bool second, out double dotProduct)
    {
        double squared = 0;
        dotProduct = 0;
        var index = 0;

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
            squared += 2d * count + 1;
            count++;

            // Repeated words keep the same frequency entry and addition order.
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
            }
        }

        return squared;
    }
}
