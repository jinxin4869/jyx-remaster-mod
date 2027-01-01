using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure, Unity-independent LRU key eviction tracker used to bound uncompressed
    /// high-resolution background textures (Maps / BattleBg / CGs) in 32-bit process memory.
    /// </summary>
    public sealed class LruEvictionTracker
    {
        private readonly int _capacity;
        private readonly LinkedList<string> _order = new LinkedList<string>();
        private readonly Dictionary<string, LinkedListNode<string>> _nodes;

        public LruEvictionTracker(int capacity, StringComparer comparer = null)
        {
            _capacity = Math.Max(1, capacity);
            _nodes = new Dictionary<string, LinkedListNode<string>>(comparer ?? StringComparer.OrdinalIgnoreCase);
        }

        public int Count
        {
            get { return _nodes.Count; }
        }

        public int Capacity
        {
            get { return _capacity; }
        }

        /// <summary>
        /// Marks a key as most-recently used. If inserting a new key exceeds capacity,
        /// returns the evicted least-recently-used key; otherwise returns null.
        /// </summary>
        public string Touch(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            LinkedListNode<string> existing;
            if (_nodes.TryGetValue(key, out existing))
            {
                _order.Remove(existing);
                _order.AddFirst(existing);
                return null;
            }

            LinkedListNode<string> node = _order.AddFirst(key);
            _nodes[key] = node;

            if (_nodes.Count > _capacity && _order.Last != null)
            {
                string evicted = _order.Last.Value;
                _order.RemoveLast();
                _nodes.Remove(evicted);
                return evicted;
            }

            return null;
        }

        public bool Remove(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            LinkedListNode<string> node;
            if (_nodes.TryGetValue(key, out node))
            {
                _order.Remove(node);
                _nodes.Remove(key);
                return true;
            }

            return false;
        }

        public bool Contains(string key)
        {
            return !string.IsNullOrEmpty(key) && _nodes.ContainsKey(key);
        }
    }
}
