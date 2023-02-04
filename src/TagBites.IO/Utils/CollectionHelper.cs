namespace TagBites.Utils;

internal static class CollectionHelper
{
#if !NET6_0_OR_GREATER
    public static IEnumerable<TSource> DistinctBy<TSource, TKey>(this IEnumerable<TSource> collection, Func<TSource, TKey> selector)
    {
        var hs = new HashSet<TKey>();

        foreach (var item in collection)
            if (hs.Add(selector(item)))
                yield return item;
    }
#endif
}
