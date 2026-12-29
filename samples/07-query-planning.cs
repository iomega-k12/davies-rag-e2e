#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Phase 2: a question goes in, a search plan comes out.
//   What does the model choose, and what does the code not let it choose?
//
// This needs Azure, but not Qdrant: nothing is searched.
// Run:               dotnet run samples\07-query-planning.cs
// Another question:  dotnet run samples\07-query-planning.cs -- "My stuff was nicked"

using Microsoft.Extensions.AI;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Models;
using Rag.Core.Routing;
using Rag.Core.Search;

try
{
    var paths = ProjectPaths.Find();
    var rules = FolderRules.Load(Path.Combine(paths.Data, "..", "src", "Rag.Core", "Configuration", "folders.json"));
    var planner = new QueryPlanner(ChatClientFactory.Create(Settings.Load(paths.EnvFile)), rules);

    var business = new UserAccess("US business user", "business_user", "US");
    var executive = new UserAccess("Executive", "executive", UserAccess.AllRegions);

    if (args.Length > 0)
    {
        await ShowAsync(executive, string.Join(' ', args));
        return 0;
    }

    // 1. Other words: documents say "theft of personal property".
    await ShowAsync(business, "My stuff was nicked");

    // 2. A follow-up question means nothing without the chat.
    await ShowAsync(business, "What about travel?",
        new(ChatRole.User, "How do I cancel my home policy?"), new(ChatRole.Assistant, "Write to us. The policy ends on the date you name."));

    // 3. The same question from two users. The model only sees the sources that code lists for each of them.
    await ShowAsync(executive, "What was the net profit in 2025?");
    await ShowAsync(business, "What was the net profit in 2025?");
    return 0;

    async Task ShowAsync(UserAccess user, string question, params ChatMessage[] chat)
    {
        var request = new SearchRequest(question);
        var allowed = SourceCatalog.For(user, request, rules);
        var plan = await planner.PlanAsync(user, request, chat);

        Console.WriteLine($"\n{user.Name}: {question}");
        Console.WriteLine($"  May choose:    {string.Join(", ", allowed.Select(source => source.Name))}");
        Console.WriteLine($"  Chosen:        {string.Join(", ", plan.Sources)}{(plan.Product is null ? "" : $", only {plan.Product}")}");
        Console.WriteLine($"  Understood as: {plan.Question}");
        foreach (var search in plan.MoreSearches)
            Console.WriteLine($"  Also searches: {search}");
    }
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}
