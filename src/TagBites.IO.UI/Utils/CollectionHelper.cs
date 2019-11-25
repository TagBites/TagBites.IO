using System;
using System.Collections.Generic;
using System.Linq;

namespace TagBites.Utils
{
    internal static class CollectionHelper
    {
        public static bool RecursiveAny<TSource>(TSource root, Func<TSource, TSource> recursiveSelector, Func<TSource, bool> predicate)
        {
            for (var i = root; i != null; i = recursiveSelector(i))
                if (predicate(i))
                    return true;

            return false;
        }
        public static int RecursiveCount<TSource>(TSource root, Func<TSource, TSource> recursiveSelector)
        {
            var count = 0;

            for (var i = root; i != null; i = recursiveSelector(i))
                ++count;

            return count;
        }

        public static IEnumerable<TSource> Recursive<TSource>(TSource root, Func<TSource, TSource> recursiveSelector)
        {
            for (var i = root; i != null; i = recursiveSelector(i))
                yield return i;
        }
        public static IEnumerable<TResult> Recursive<TSource, TResult>(TSource root, Func<TSource, TSource> recursiveSelector, Func<TSource, TResult> selector)
        {
            for (var i = root; i != null; i = recursiveSelector(i))
                yield return selector(i);
        }
        public static IEnumerable<TResult> RecursiveMany<TSource, TResult>(TSource root, Func<TSource, TSource> recursiveSelector, Func<TSource, IEnumerable<TResult>> selector)
        {
            for (var i = root; i != null; i = recursiveSelector(i))
                foreach (var item in selector(i))
                    yield return item;
        }

        public static IEnumerable<TSource> Recursive<TSource>(TSource root, Func<TSource, IEnumerable<TSource>> recursiveItemsSelector)
        {
            return root != null
                ? Recursive(new[] { root }, recursiveItemsSelector)
                : Enumerable.Empty<TSource>();
        }
        public static IEnumerable<TResult> Recursive<TSource, TResult>(TSource root, Func<TSource, IEnumerable<TSource>> recursiveItemsSelector, Func<TSource, TResult> selector)
        {
            return root != null
                ? Recursive(new[] { root }, recursiveItemsSelector, selector)
                : Enumerable.Empty<TResult>();
        }
        public static IEnumerable<TResult> RecursiveMany<TSource, TResult>(TSource root, Func<TSource, IEnumerable<TSource>> recursiveItemsSelector, Func<TSource, IEnumerable<TResult>> selector)
        {
            return root != null
                ? RecursiveMany(new[] { root }, recursiveItemsSelector, selector)
                : Enumerable.Empty<TResult>();
        }

        public static IEnumerable<TSource> Recursive<TSource>(this IEnumerable<TSource> items, Func<TSource, TSource> recursiveSelector)
        {
            foreach (var root in items)
                for (var i = root; i != null; i = recursiveSelector(i))
                    yield return i;
        }
        public static IEnumerable<TResult> Recursive<TSource, TResult>(this IEnumerable<TSource> items, Func<TSource, TSource> recursiveSelector, Func<TSource, TResult> selector)
        {
            foreach (var root in items)
                for (var i = root; i != null; i = recursiveSelector(i))
                    yield return selector(i);
        }
        public static IEnumerable<TResult> RecursiveMany<TSource, TResult>(this IEnumerable<TSource> items, Func<TSource, TSource> recursiveSelector, Func<TSource, IEnumerable<TResult>> selector)
        {
            foreach (var root in items)
                for (var i = root; i != null; i = recursiveSelector(i))
                    foreach (var item in selector(i))
                        yield return item;
        }

        public static IEnumerable<TSource> Recursive<TSource>(this IEnumerable<TSource> items, Func<TSource, IEnumerable<TSource>> recursiveItemsSelector)
        {
            var stack = new LinkedList<TSource>(items);
            while (stack.Count > 0)
            {
                var node = stack.First;
                yield return node.Value;

                var childItems = recursiveItemsSelector(node.Value);
                if (childItems != null)
                    foreach (var next in childItems)
                        node = stack.AddAfter(node, next);

                stack.RemoveFirst();
            }
        }
        public static IEnumerable<TResult> Recursive<TSource, TResult>(this IEnumerable<TSource> items, Func<TSource, IEnumerable<TSource>> recursiveItemsSelector, Func<TSource, TResult> selector)
        {
            var queue = new Queue<TSource>(items);
            while (queue.Count > 0)
            {
                var element = queue.Dequeue();
                yield return selector(element);

                var childItems = recursiveItemsSelector(element);
                if (childItems != null)
                    foreach (var next in childItems)
                        queue.Enqueue(next);
            }
        }
        public static IEnumerable<TResult> RecursiveMany<TSource, TResult>(this IEnumerable<TSource> items, Func<TSource, IEnumerable<TSource>> recursiveItemsSelector, Func<TSource, IEnumerable<TResult>> selector)
        {
            var queue = new Queue<TSource>(items);
            while (queue.Count > 0)
            {
                var element = queue.Dequeue();
                var values = selector(element);

                if (values != null)
                    foreach (var item in values)
                        yield return item;

                var childItems = recursiveItemsSelector(element);
                if (childItems != null)
                    foreach (var next in childItems)
                        queue.Enqueue(next);
            }
        }
    }
}
