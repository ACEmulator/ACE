using System;
using System.Collections.Generic;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Keeps the nodes taken out of linked lists, for the entries that are added later on the same thread.
    /// </summary>
    internal static class NodePool<T>
    {
        private const int MaxPooledPerThread = 64;

        [ThreadStatic]
        private static Stack<LinkedListNode<T>> pool;

        /// <summary>
        /// Adds a value at the end of a list, in a kept node when there is one.
        /// </summary>
        public static void AddLast(LinkedList<T> list, T value)
        {
            var node = Take(value);

            if (node != null)
                list.AddLast(node);
            else
                list.AddLast(value);
        }

        public static void AddFirst(LinkedList<T> list, T value)
        {
            var node = Take(value);

            if (node != null)
                list.AddFirst(node);
            else
                list.AddFirst(value);
        }

        private static LinkedListNode<T> Take(T value)
        {
            var nodes = pool;

            if (nodes == null || nodes.Count == 0)
                return null;

            var node = nodes.Pop();

            node.Value = value;

            return node;
        }

        /// <summary>
        /// Takes a node out of its list and keeps it. The caller must hold no reference to the node afterwards: it turns up in another list.
        /// </summary>
        public static void Remove(LinkedList<T> list, LinkedListNode<T> node)
        {
            list.Remove(node);

            var nodes = pool ??= new Stack<LinkedListNode<T>>();

            if (nodes.Count >= MaxPooledPerThread)
                return;

            node.Value = default;

            nodes.Push(node);
        }
    }
}
