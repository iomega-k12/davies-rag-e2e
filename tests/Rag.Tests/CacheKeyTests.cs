using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Search;

namespace Rag.Tests;

public class CacheKeyTests
{
    private static readonly CacheKey Key = new("business_user", "US", null, null, "answer 2", "model", "documents");

    [Fact]
    public void Every_part_changes_the_scope()
    {
        CacheKey[] others =
        [
            Key with { Role = "executive" }, Key with { Region = "EU" }, Key with { Product = "home" }, Key with { Category = "home" },
            Key with { Prompts = "answer 3" }, Key with { Models = "other" }, Key with { Documents = "changed" }, Key with { Style = AnswerStyle.Brief },
        ];

        Assert.Equal(others.Length + 1, others.Append(Key).Select(key => key.Scope).Distinct().Count());
        Assert.Equal(Key.Scope, (Key with { }).Scope);
    }

    [Fact]
    public void Text_can_not_move_from_one_part_to_the_next() =>
        Assert.NotEqual((Key with { Role = "ab", Region = "c" }).Scope, (Key with { Role = "a", Region = "bc" }).Scope);

    [Fact]
    public void The_name_of_the_user_and_the_question_are_not_part_of_it()
    {
        var first = CacheKey.Create(new UserAccess("One", "business_user", "US"), new SearchRequest("Fire?"), "", "", "");
        var second = CacheKey.Create(new UserAccess("Two", "business_user", "US"), new SearchRequest("Flood?"), "", "", "");

        Assert.Equal(first, second);
    }
}
