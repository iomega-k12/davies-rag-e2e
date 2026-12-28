using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Search;

namespace Rag.Core.Routing;

/// <summary>Lists the sources that this user may search. Code makes the list, so the model never hears of the others.</summary>
public static class SourceCatalog
{
    public static IReadOnlyList<DocumentSource> For(UserAccess user, SearchRequest request, FolderRules rules) =>
        [.. AccessRules.AllowedFolders(user, rules)
            .Where(folder => request.Category is null || folder.Category == request.Category)
            .Select(folder => new DocumentSource(folder.Category, folder.Description, folder.Products))];
}
