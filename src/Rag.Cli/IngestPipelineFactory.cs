using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Parsing;
using Rag.Core.Pipeline;
using Rag.Core.Storage;

namespace Rag.Cli;

/// <summary>Builds the pipeline the same way for a run by hand and a scheduled run.</summary>
internal static class IngestPipelineFactory
{
    public static IngestPipeline Create(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant) =>
        new(rules, new OcrReader(paths.OcrLanguages), new Embedder(settings), new ChunkStore(qdrant));
}
