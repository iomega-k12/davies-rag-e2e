using Microsoft.Extensions.AI;
using Rag.Core.WebSearch;

namespace Rag.Tests;

public class QueryCleanerTests
{
    private static readonly HashSet<string> None = [];

    [Theory]
    [InlineData("GDPR article 17 right to erasure", "GDPR article 17 right to erasure")]
    [InlineData("Regulation 2016/679 deadline 2024 2025", "Regulation 2016/679 deadline 2024 2025")]
    [InlineData("flood law asha.verma@example.com", "flood law")]
    [InlineData("flood law 07700 900101", "flood law")]
    [InlineData("flood law +44 (0)7700 900101", "flood law")]
    [InlineData("flood law CUS-1001 pol-1002 CLM 1003", "flood law")]
    [InlineData("rights of customer Asha Verma under GDPR", "rights of under GDPR")]     // the model missed the name
    [InlineData("tax rules for Mrs. O'Neill-Smith", "tax rules for")]
    public void Private_details_are_removed_without_help_from_a_model(string query, string expected) =>
        Assert.Equal(expected, QueryCleaner.Clean(query, [], None));

    [Fact]
    public void Each_word_of_a_private_detail_is_removed() =>
        Assert.Equal("flood law in", QueryCleaner.Clean("flood law VERMA in Leeds Asha", ["Asha Verma", "Leeds"], None));

    [Theory]
    [InlineData("news about customer Asha Verma")]
    [InlineData("Asha Verma phone number")]
    [InlineData("CLM-1001")]
    [InlineData("")]
    public void If_nothing_useful_is_left_there_is_no_query(string query) =>
        Assert.Null(QueryCleaner.Clean(query, ["Asha Verma"], None));

    [Fact]
    public void Words_that_only_the_assistant_used_are_not_sent()
    {
        ChatMessage[] chat = [new(ChatRole.User, "Who has a claim about water?"), new(ChatRole.Assistant, "Okafor in Manchester, 3,400 pounds, water damage.")];
        var request = WebSearchRequest.Create("Search online for the usual cost", "Usual cost of water damage in Manchester for Okafor", chat)!;

        Assert.Equal("Usual cost of water in for", QueryCleaner.Clean(request.Question, [], request.ChatWords));
    }

    [Theory]
    [InlineData("Search online for GDPR article 17", true)]
    [InlineData("What does GDPR say about erasure? Please search the web.", true)]
    [InlineData("Look up the EU travel rules online", true)]
    [InlineData("What does our policy say about luggage, and search online for the airline rules", true)]
    [InlineData("What does GDPR say about deleting customer data?", false)]
    [InlineData("Can I report a claim online?", false)]
    [InlineData("Can I check my claim online?", false)]
    [InlineData("Is online fraud covered?", false)]
    [InlineData("Does the policy cover web hosting?", false)]
    public void Only_a_clear_wish_starts_an_online_search(string question, bool expected) =>
        Assert.Equal(expected, WebSearchRequest.IsAsked(question));
}
