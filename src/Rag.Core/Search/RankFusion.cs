namespace Rag.Core.Search;

/// <summary>Reciprocal Rank Fusion: merges lists by position, because their scores can't be compared.</summary>
internal static class RankFusion
{
    /// <summary>The usual value. A low value would let the first few positions decide almost everything.</summary>
    internal const int K = 60;

    /// <summary>Each list gives an item 1 / (60 + position). An item that is high in both lists gets the most.</summary>
    public static IReadOnlyList<(T Item, float Score)> Merge<T, TKey>(Func<T, TKey> key, params IReadOnlyList<T>[] lists) where TKey : notnull =>
        [.. lists
            .SelectMany(list => list.Select((item, position) => (Item: item, Points: 1f / (K + position))))
            .GroupBy(entry => key(entry.Item))
            .Select(group => (group.First().Item, Score: group.Sum(entry => entry.Points)))
            .OrderByDescending(entry => entry.Score)];
}
