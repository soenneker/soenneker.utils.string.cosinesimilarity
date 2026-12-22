using AwesomeAssertions;
using Soenneker.Tests.HostedUnit;


namespace Soenneker.Utils.String.CosineSimilarity.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class CosineSimilarityStringUtilTests : HostedUnitTest
{

    public CosineSimilarityStringUtilTests(Host host) : base(host)
    {
    }

    [Test]
    public void Equivalent_words_match_at_unicode_separators_and_end_of_input()
    {
        const string first = "alpha\u2002alphabet\tbeta";
        const string second = "BETA\nALPHA\u00a0Alphabet";
        CosineSimilarityStringUtil.CalculateSimilarity(first, second).Should().BeApproximately(1d, 1e-14);
        CosineSimilarityStringUtil.CalculateSimilarity(second, first).Should().BeApproximately(1d, 1e-14);
    }

    [Test]
    public void Shared_suffix_keeps_partial_words_and_repeated_tokens()
    {
        string tail = string.Join(" ", System.Linq.Enumerable.Range(0, 500));
        string left = "apple 1 2 " + tail;
        string right = "pineapple 2 1 " + tail;
        double expected = 506d / (System.Math.Sqrt(507d) * System.Math.Sqrt(507d));
        CosineSimilarityStringUtil.CalculateSimilarity(left, right).Should().Be(expected);
        CosineSimilarityStringUtil.CalculateSimilarity(right, left).Should().Be(expected);
    }

    [Test]
    [Arguments(256)]
    [Arguments(1024)]
    [Arguments(4096)]
    public void Large_vocabularies_keep_shared_entries_after_growth(int length)
    {
        string left = string.Join(" ", System.Linq.Enumerable.Range(0, length));
        string right = string.Join(" ", System.Linq.Enumerable.Range(length / 2, length));
        double expected = (length / 2d) / (System.Math.Sqrt(length) * System.Math.Sqrt(length));

        CosineSimilarityStringUtil.CalculateSimilarity(left, right).Should().Be(expected);
        CosineSimilarityStringUtil.CalculateSimilarity(right, left).Should().Be(expected);
    }

    [Test]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(513)]
    public void Shared_words_also_appearing_after_the_split_count_correctly(int length)
    {
        string prefix = string.Join(" ", System.Linq.Enumerable.Range(0, length));
        string first = prefix + "  0 0 apple";
        string second = prefix + "  1 1 apricot";
        double expected = (length + 4d) / (System.Math.Sqrt(length + 9d) * System.Math.Sqrt(length + 9d));

        CosineSimilarityStringUtil.CalculateSimilarity(first, second).Should().Be(expected);
        CosineSimilarityStringUtil.CalculateSimilarity(second, first).Should().Be(expected);
    }

    [Test]
    public void A_partial_word_at_the_split_remains_distinct()
    {
        string word = new string('x', 130);
        string first = word + " repeat repeat item";
        string second = word + " repeat repeat items";
        double expected = 5d / (System.Math.Sqrt(6d) * System.Math.Sqrt(6d));

        CosineSimilarityStringUtil.CalculateSimilarity(first, second).Should().Be(expected);
    }

    [Test]
    [Arguments(24)]
    [Arguments(25)]
    [Arguments(513)]
    public void Counts_survive_table_growth_and_reuse(int size)
    {
        var words = new string[size];
        for (int i = 0; i < size; i++)
            words[i] = "w" + i;

        string first = string.Join(" ", words);
        string second = string.Join(" ", words, 1, size - 1) + " extra";
        double expected = (size - 1d) / size;
        for (int i = 0; i < 3; i++)
        {
            CosineSimilarityStringUtil.CalculateSimilarity(first, second).Should().BeApproximately(expected, 1e-12);
            CosineSimilarityStringUtil.CalculateSimilarity(second, first).Should().BeApproximately(expected, 1e-12);
        }
    }

    [Test]
    public void Repeated_words_keep_exact_boundaries_and_case_insensitive_weights()
    {
        string input = "  A A\tA\u2003aa   ";
        CosineSimilarityStringUtil.CalculateSimilarity(input, "a aa aa").Should().BeApproximately(5d / System.Math.Sqrt(50), 1e-12);
    }

    [Test]
    public void Duplicate_words_and_mixed_case_have_their_full_weight()
    {
        CosineSimilarityStringUtil.CalculateSimilarity("A a b", "a B b").Should().BeApproximately(0.8, 1e-12);
    }

    [Test]
    [Arguments("", "", 1)]
    [Arguments("abc", "", 0)]
    [Arguments("", "xyz", 0)]
    [Arguments("kitten", "sitting", 0)]
    [Arguments("kitten", "kitten", 1)]
    [Arguments("abc", "def", 0)]
    [Arguments("abcdef", "abc", 0)]
    [Arguments("abc", "abcd", 0)]
    [Arguments("this is sitting on a porch", "this is sitting", .7071)]
    [Arguments("the cat sat on a hat", "sad on a hat", .6123)]
    [Arguments("this is a test", "this is another test", .75)]
    public void CalculateSimilarity_Returns_Correct_Similarity_Score(string str1, string str2, double expectedScore)
    {
        double similarityScore = CosineSimilarityStringUtil.CalculateSimilarity(str1, str2);

        similarityScore.Should().BeApproximately(expectedScore, 0.001);
    }


    [Test]
    [Arguments("", "", 100.0)]
    [Arguments("abc", "", 0.0)]
    [Arguments("", "xyz", 0.0)]
    [Arguments("kitten", "sitting", 0)]
    [Arguments("kitten", "kitten", 100.0)]
    [Arguments("abc", "def", 0.0)]
    [Arguments("abcdef", "abc", 0.0)]
    [Arguments("this is sitting on a porch", "this is sitting", 70.71)]
    public void CalculateSimilarityPercentage_Returns_Correct_Percentage(string str1, string str2, double expectedPercentage)
    {
        double similarityPercentage = CosineSimilarityStringUtil.CalculateSimilarityPercentage(str1, str2);

        similarityPercentage.Should().BeApproximately(expectedPercentage, 0.001);
    }

    [Test]
    public void Repeated_words_stop_at_partial_matches_and_repeated_spaces()
    {
        string run = string.Concat(System.Linq.Enumerable.Repeat("abc ", 64));
        double score = CosineSimilarityStringUtil.CalculateSimilarity(run + "abcd  abc", "abc abcd");
        score.Should().BeApproximately(66d / (System.Math.Sqrt(4226) * System.Math.Sqrt(2)), 1e-12);
    }
}
