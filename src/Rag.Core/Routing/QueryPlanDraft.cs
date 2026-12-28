using System.ComponentModel;

namespace Rag.Core.Routing;

/// <summary>What the model returns, as JSON. <see cref="PlanValidator"/> turns it into a plan.</summary>
/// <remarks><see cref="NeedsChat"/> comes first on purpose: once the model has written "true", it rarely copies the question.</remarks>
public sealed record QueryPlanDraft(
    [property: Description("True if someone who can't see the chat wouldn't know what the question asks")] bool NeedsChat,
    [property: Description("The question, complete without the chat")] string Question,
    [property: Description("0 to 2 other versions in insurance language")] string[] Searches,
    [property: Description("Names of the sources to search")] string[] Sources,
    [property: Description("The product that the question is about, or an empty text")] string Product);
