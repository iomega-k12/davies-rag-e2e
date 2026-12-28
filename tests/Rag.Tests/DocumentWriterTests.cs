using Rag.Core;
using Rag.Core.Generation;

namespace Rag.Tests;

public sealed class DocumentWriterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("rag-tests-").FullName;

    private static readonly DocumentOutline Outline = new(
        "Sample policy", "Northwind Mutual", "home insurance policy", "Write plainly.", "Letter", "us-policies", ["The deductible is $1,000."],
        [new OutlineChapter("1", "What you pay",
        [
            new OutlineSection("1.1", "Your deductible", "How it works.", 50, ["$1,000"]),
            new OutlineSection("1.2", "Your premium", "How to pay.", 50, []),
        ])], "home", "HO-100");

    [Fact]
    public async Task A_second_run_makes_no_calls()
    {
        var first = await Writer(new("You pay $1,000.")).WriteAsync(Outline);
        var unused = new FakeTextGenerator("Different text with $1,000.");
        var second = await Writer(unused).WriteAsync(Outline);

        Assert.Equal(2, first.LlmCalls);
        Assert.Equal(0, second.LlmCalls);
        Assert.Equal(0, unused.Calls);
        Assert.Equal("You pay $1,000.", second.Texts["1.1"]);
    }

    [Fact]
    public async Task Reset_writes_everything_again()
    {
        await Writer(new("You pay $1,000.")).WriteAsync(Outline);
        var writer = Writer(new("You now pay $1,000."));

        writer.Reset(Outline);
        var document = await writer.WriteAsync(Outline);

        Assert.Equal(2, document.LlmCalls);
        Assert.Equal("You now pay $1,000.", document.Texts["1.1"]);
    }

    [Theory]
    [InlineData("You pay $900.")]              // required fact is missing
    [InlineData("# Heading\n\nYou pay $1,000.")] // formatting that isn't allowed
    public async Task A_section_with_problems_is_retried_once_and_never_saved(string answer)
    {
        var generator = new FakeTextGenerator(answer);
        var outline = Outline with { Chapters = [Outline.Chapters[0] with { Sections = [Outline.Chapters[0].Sections[0]] }] };

        await Assert.ThrowsAsync<RagException>(() => Writer(generator).WriteAsync(outline));

        Assert.Equal(2, generator.Calls);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task An_invented_figure_is_not_saved()
    {
        var generator = new FakeTextGenerator("You pay $1,000, or $750 online.");

        var error = await Assert.ThrowsAsync<RagException>(() => Writer(generator).WriteAsync(Outline));

        Assert.Contains("$750", error.Message);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task A_figure_invented_by_hand_is_found_in_the_saved_text()
    {
        await Writer(new("You pay $1,000.")).WriteAsync(Outline);
        File.WriteAllText(Path.Combine(_folder, "1.2.md"), "Your premium is $99.");

        var error = await Assert.ThrowsAsync<RagException>(() => Writer(new("unused")).WriteAsync(Outline));

        Assert.Contains("1.2: $99", error.Message);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private DocumentWriter Writer(FakeTextGenerator generator) => new(generator, _folder);
}
