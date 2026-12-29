using Rag.Core.Caching;

namespace Rag.Tests;

public class ExactTermsTests
{
    [Theory]
    [InlineData("What does HO-110 cover?", "What does HO-120 cover?")]
    [InlineData("The 2009 limit?", "The 2025 limit?")]
    [InlineData("Is a $500 ring covered?", "Is a $5,000 ring covered?")]
    [InlineData("Is a $500 ring covered?", "Is a €500 ring covered?")]
    [InlineData("What was the profit in 2025?", "What was the profit?")]
    [InlineData("How do I cancel my home policy?", "How do I cancel my auto policy?")]
    [InlineData("Does it cover the US?", "Does it cover the EU?")]
    [InlineData("Is my car covered in the US?", "Is my car covered?")]
    public void Different(string first, string second) => Assert.False(ExactTerms.Agree(first, second));

    [Theory]
    [InlineData("Is a $1,500 ring covered?", "My ring cost 1500 dollars. Is it covered?")]
    [InlineData("Is a €1,500 ring covered?", "Is a ring for 1500 euros covered?")]
    [InlineData("What is ho-110?", "Tell me about HO-110")]
    [InlineData("Is my car covered?", "Do you insure my vehicle?")]
    [InlineData("What is the deductible for a river flood?", "What do I pay if a river floods my home?")]
    [InlineData("Does it cover Europe?", "Does it cover the EU?")]
    [InlineData("Will you pay us?", "Do you pay?")]
    public void Not_different(string first, string second) => Assert.True(ExactTerms.Agree(first, second));
}
