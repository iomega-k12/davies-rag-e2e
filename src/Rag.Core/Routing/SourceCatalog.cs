using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Search;

namespace Rag.Core.Routing;

/// <summary>Lists the sources that this user may search. Code makes the list, so the model never hears of the others.</summary>
public static class SourceCatalog
{
    private static readonly DocumentSource Database = new(DocumentSource.CustomerDatabase,
        "Live records of single customers: their names and contact details, the policies they hold with type, status, end date, premium and limit, "
        + "and their claims with status and amounts. Numbers start with CUS-, POL- or CLM-. "
        + "Choose it for questions about such records, also to list, count or add them up. "
        + "It can also compare them, for example by city, type or status. The reports of the company have some totals too: "
        + "if a question about numbers, sums, averages or rankings of customers, policies or claims names no year, choose both. "
        + "It doesn't say what a policy covers, and nothing about the results of the company.", []);

    private static readonly DocumentSource Tools = new(DocumentSource.AssistantTools,
        "Not documents, but what the assistant can do itself: tell the current weather or the local time in a city, "
        + "and show, remember or change this user's own preferences (display name, home city, temperature unit, response style, language, food, travel, stay). "
        + "Choose only this one if the message is about nothing else. Never choose it for damage by weather, or for what a policy covers on a trip.", []);

    /// <param name="hasDatabase">False if there is no customer database to ask.</param>
    /// <param name="hasTools">False if nobody could use the tools, as on the command line.</param>
    public static IReadOnlyList<DocumentSource> For(UserAccess user, SearchRequest request, FolderRules rules, bool hasDatabase = false, bool hasTools = false) =>
        [.. AccessRules.AllowedFolders(user, rules)
            .Where(folder => request.Category is null || folder.Category == request.Category)
            .Select(folder => new DocumentSource(folder.Category, folder.Description, folder.Products)),
            // The user's filters are about documents. Whoever sets one doesn't want customer records.
            .. hasDatabase && AccessRules.MaySeeCustomers(user) && request is { Category: null, Product: null } ? [Database] : Array.Empty<DocumentSource>(),
            .. hasTools ? [Tools] : Array.Empty<DocumentSource>()];
}
