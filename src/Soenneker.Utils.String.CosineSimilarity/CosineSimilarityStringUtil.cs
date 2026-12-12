using System.Runtime.InteropServices;
using System.Collections.Generic;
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

        var counts = new Dictionary<string, (int First, int Second)>(StringComparer.OrdinalIgnoreCase);
        double firstSquared = Accumulate(s1, counts, false, out _);
        if (firstSquared == 0)
            return 0;

        double secondSquared = Accumulate(s2, counts, true, out double dotProduct);
        if (secondSquared == 0)
            return 0;

        return Math.Min(1, dotProduct / (Math.Sqrt(firstSquared) * Math.Sqrt(secondSquared)));
    }

    private static double Accumulate(ReadOnlySpan<char> span, Dictionary<string, (int First, int Second)> counts,
        bool second, out double dotProduct)
    {
        var lookup = counts.GetAlternateLookup<ReadOnlySpan<char>>();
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

            ReadOnlySpan<char> word = span[start..index];

            ref var pair = ref CollectionsMarshal.GetValueRefOrAddDefault(lookup, word, out _);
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
