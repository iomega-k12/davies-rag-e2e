using Rag.Core.Routing;

namespace Rag.Tests;

public class PlanValidatorTests
{
    private static readonly DocumentSource Us = new("us_policy", "US policies", ["home", "travel"]);
    private static readonly DocumentSource Eu = new("eu_policy", "EU policies", ["home", "travel"]);
    private static readonly DocumentSource Financial = new("financial", "Reports", []);

    [Theory]
    [InlineData("us_policy", "us_policy")]
    [InlineData("financial,us_policy", "us_policy")]
    [InlineData("financial", "us_policy,eu_policy")]      // nothing allowed is left, so everything allowed is searched
    [InlineData("made_up", "us_policy,eu_policy")]
    [InlineData("", "us_policy,eu_policy")]
    public void Only_allowed_sources_remain(string chosen, string expected) =>
        Assert.Equal(expected.Split(','), Check(new(false, "Q", [], chosen.Split(','), ""), "Q", [], Us, Eu).Sources);

    [Theory]
    [InlineData("What about travel?", "How do I cancel a travel policy?", "How do I cancel a travel policy?")]
    [InlineData("And HO-120?", "What does the endorsement cost?", "And HO-120?")]            // lost a code
    [InlineData("And over $500?", "What about losses over $5,000?", "And over $500?")]       // changed an amount
    [InlineData("And travel?", "What was the travel limit in 2019?", "And travel?")]         // invented a year
    [InlineData("And the old one?", "What did the 2009 edition say?", "What did the 2009 edition say?")]   // from the chat
    [InlineData("And the year before?", "What was it in 2008?", "What was it in 2008?")]
    [InlineData("And travel?", "", "And travel?")]
    public void A_rewrite_must_keep_codes_and_amounts(string question, string rewritten, string expected) =>
        Assert.Equal(expected, Check(new(false, rewritten, [], [], ""), question, ["Is there a 2009 edition?"], Us).Question);

    [Fact]
    public void A_first_question_is_never_changed() =>
        Assert.Equal("Is it covered?", Check(new(false, "Is flood covered?", [], [], ""), "Is it covered?", [], Us).Question);

    [Fact]
    public void At_most_two_useful_searches_are_added() =>
        Assert.Equal(["b", "c"], Check(new(false, "", ["a", " ", "b", "limit of $900", "B", "c", "d"], [], ""), "A", [], Us).MoreSearches);

    [Fact]
    public void A_product_is_only_used_if_every_chosen_source_has_it()
    {
        Assert.Equal("home", Check(new(false, "", [], ["us_policy"], "home"), "Q", [], Us, Financial).Product);
        Assert.Null(Check(new(false, "", [], ["us_policy", "financial"], "home"), "Q", [], Us, Financial).Product);
        Assert.Null(Check(new(false, "", [], [], "boat"), "Q", [], Us).Product);
        Assert.Null(PlanValidator.Check(new(false, "", [], [], "home"), "Q", [], [Us], userProduct: "travel").Product);
    }

    [Fact]
    public void Missing_fields_mean_search_everything()
    {
        var plan = Check(new(false, null!, null!, null!, null!), "Q", [], Us, Eu);

        Assert.Equal(("Q", 0, 2, null, false), (plan.Question, plan.MoreSearches.Count, plan.Sources.Count, plan.Product, plan.IsNarrowed));
    }

    private static QueryPlan Check(QueryPlanDraft draft, string question, string[] history, params DocumentSource[] allowed) =>
        PlanValidator.Check(draft, question, history, allowed, userProduct: null);
}
