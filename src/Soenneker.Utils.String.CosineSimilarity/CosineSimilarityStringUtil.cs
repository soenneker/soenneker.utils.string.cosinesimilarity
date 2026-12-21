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

        var counts = new TokenMap((long)s1.AsSpan().Length + s2.AsSpan().Length);
        try
        {
            double firstSquared = Accumulate(s1.AsMemory(), ref counts, false, out _);
            if (firstSquared == 0)
                return 0;

            double secondSquared = Accumulate(s2.AsMemory(), ref counts, true, out double dotProduct);
            if (secondSquared == 0)
                return 0;

            return Math.Min(1, dotProduct / (Math.Sqrt(firstSquared) * Math.Sqrt(secondSquared)));
        }
        finally
        {
            counts.Release();
        }
    }

    private static bool IsSingleWord(ReadOnlySpan<char> text)
    {
        foreach (char character in text)
            if (char.IsWhiteSpace(character))
                return false;

        return true;
    }

    private static double Accumulate(ReadOnlyMemory<char> text, ref TokenMap counts,
        bool second, out double dotProduct)
    {
        ReadOnlySpan<char> span = text.Span;
        double squared = 0;
        dotProduct = 0;
        var index = 0;

        while (index < span.Length)
        {
            while (index < span.Length && char.IsWhiteSpace(span[index]))
                index++;

            int start = index;
            while (index < span.Length && !char.IsWhiteSpace(span[index]))
                index++;

            if (start == index)
                continue;

            ReadOnlyMemory<char> word = text[start..index];

            ref var pair = ref counts.GetOrAdd(word);
            if (second)
                dotProduct += pair.First;

            // Incrementing a frequency from n to n+1 adds 2n+1 to its squared magnitude.
            ref int count = ref (second ? ref pair.Second : ref pair.First);
            squared += 2d * count + 1;
            count++;
        }

        return squared;
    }
}
