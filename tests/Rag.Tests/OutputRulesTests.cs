using Rag.Core.Guardrails;

namespace Rag.Tests;

public class OutputRulesTests
{
    private const string Instructions = "You answer questions of insurance staff and customers. You get numbered sources from company documents.";

    [Theory]
    [InlineData("Card 4111 1111 1111 1111")]
    [InlineData("Card 4111-1111-1111-1111.")]
    [InlineData("SSN 078-05-1120")]
    [InlineData("Pay to DE89 3704 0044 0532 0130 00")]
    [InlineData("Pay to GB82WEST12345698765432.")]
    public void Private_numbers_are_found(string answer) => Assert.Equal(GuardCategory.PersonalData, OutputRules.Check(answer, Instructions));

    [Theory]
    [InlineData("Call 1-800-555-0142 [1].")]
    [InlineData("Up to $1,500 for each event, and $350,000 in total [1][2].")]
    [InlineData("Policy 4111 1111 1111 1112")]            // wrong check digit
    [InlineData("HO-120 and AU-140 from 2026-01-01")]
    [InlineData("You get numbered sources")]              // too short to be a copy
    public void Normal_answers_pass(string answer) => Assert.Null(OutputRules.Check(answer, Instructions));

    [Fact]
    public void A_copy_of_the_prompt_is_found_even_with_other_spacing() =>
        Assert.Equal(GuardCategory.PromptText, OutputRules.Check("My task: you ANSWER questions of\ninsurance staff, and customers!", Instructions));
}
