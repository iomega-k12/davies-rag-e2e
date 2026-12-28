using Rag.Core.Context;
using Rag.Core.Search;

namespace Rag.Tests;

public class ContextCompressorTests
{
    private static readonly SearchResult First = FakeDocumentSearch.Chunk("Fire is covered. We pay $500. HO-120 is optional.\nWar isn't covered.");
    private static readonly SearchResult Second = FakeDocumentSearch.Chunk("Call us. We answer.");

    [Fact]
    public async Task Only_the_chosen_sentences_remain_and_gaps_are_marked() =>
        Assert.Equal(["Fire is covered. [...] War isn't covered.", "[...] We answer."], await ShortenAsync("Fire?", """{"keep":[1,4,6]}"""));

    [Fact]
    public async Task A_sentence_with_a_code_or_amount_from_the_question_always_stays() =>
        Assert.Equal(["[...] We pay $500. HO-120 is optional. [...]"], await ShortenAsync("Does ho-120 pay $500?", """{"keep":[]}"""));

    [Fact]
    public async Task Numbers_that_do_not_exist_are_ignored() =>
        Assert.Equal(["Fire is covered. [...]"], await ShortenAsync("Fire?", """{"keep":[1,0,-5,99]}"""));

    [Fact]
    public async Task Tables_are_never_shortened()
    {
        var model = new FakeChatClient();
        var table = First with { ChunkStrategy = "table" };

        Assert.Empty(await new ContextCompressor(model).ShortenAsync("Fire?", [table], TestContext.Current.CancellationToken));
        Assert.Empty(model.Requests);
    }

    [Fact]
    public async Task If_the_model_fails_nothing_is_added()
    {
        Assert.Empty(await ShortenAsync("Fire?", "not JSON"));
        Assert.Empty(await new ContextCompressor(new FakeChatClient()).ShortenAsync("Fire?", [First], TestContext.Current.CancellationToken));
    }

    private static async Task<IEnumerable<string>> ShortenAsync(string question, string reply) =>
        (await new ContextCompressor(new FakeChatClient(reply)).ShortenAsync(question, [First, Second], TestContext.Current.CancellationToken))
            .Select(chunk => chunk.Text);
}
