using Rag.Core;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Pipeline;
using Rag.Core.Storage;

namespace Rag.Tests;

public class ChunkMetadataTests
{
    private static readonly FolderRule Rule = new("us_policies", "us_policy", "US", ["business_user", "executive"], "US policies", ["home"]);

    [Fact]
    public void Stores_all_17_fields()
    {
        string[] expected =
        [
            "document_id", "title", "source_file", "page", "section",
            "product_type", "product_code",
            "category", "region", "allowed_roles",
            "file_hash", "version", "is_active", "ingested_at",
            "chunk_strategy", "chunk_index", "text",
        ];

        var payload = Create(new DocumentInfo("Home", "home", "HO-100")).ToPayload();

        Assert.Equal(expected.Order(), payload.Keys.Order());
        Assert.Equal("us-home", payload["document_id"].StringValue);
        Assert.Equal(2, payload["version"].IntegerValue);
        Assert.True(payload["is_active"].BoolValue);
        Assert.Equal(["business_user", "executive"], payload["allowed_roles"].ListValue.Values.Select(role => role.StringValue));
    }

    [Fact]
    public void The_file_beside_the_pdf_cannot_grant_access()
    {
        var folder = Directory.CreateTempSubdirectory("rag-tests-");
        try
        {
            var pdf = Path.Combine(folder.FullName, "us-home.pdf");
            File.WriteAllText(DocumentInfo.PathFor(pdf), """{ "title": "Home", "region": "EU", "allowed_roles": ["everyone"] }""");

            var metadata = Create(DocumentInfo.LoadFor(pdf));

            Assert.Equal("US", metadata.Region);
            Assert.Equal(["business_user", "executive"], metadata.AllowedRoles);
            Assert.Equal("", metadata.ProductCode);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void An_unknown_folder_is_rejected()
    {
        var rules = new FolderRules(new Dictionary<string, FolderRule> { ["us-policies"] = Rule });

        Assert.Same(Rule, rules.Get("us-policies"));
        Assert.Throws<RagException>(() => rules.Get("other"));
    }

    private static ChunkMetadata Create(DocumentInfo info) => ChunkMetadata.Create(
        new Chunk(1, 2, "1.1 Fire", "text", "heading"), "us-policies/us-home.pdf", "hash", 2, DateTimeOffset.UnixEpoch, info, Rule);
}
