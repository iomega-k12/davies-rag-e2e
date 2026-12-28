using Qdrant.Client.Grpc;
using Rag.Core.Storage;

namespace Rag.Tests;

public class KeywordIndexTests
{
    [Fact]
    public void Chunks_can_be_ranked_with_BM25() =>
        Assert.Equal(TextScoringType.Bm25, KeywordIndex.Rules().Scoring.Type);

    [Fact]
    public void English_word_forms_match_and_common_words_are_ignored()
    {
        var rules = KeywordIndex.Rules();

        Assert.True(rules.Lowercase);
        Assert.Equal("english", rules.Stemmer.Snowball.Language);
        Assert.Equal("english", Assert.Single(rules.Stopwords.Languages));
    }
}
