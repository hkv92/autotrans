using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoTrans.Models
{
    /// <summary>
    /// Smart hotkey information with intelligence
    /// </summary>
    public class SmartHotkeyInfo
    {
        public string Name { get; set; } = "";
        public string ShortcutText { get; set; } = "";
        public string Pattern { get; set; } = "";
        public DateTime RegisteredAt { get; set; }
        public bool IsEnabled { get; set; } = true;
    }

    /// <summary>
    /// Usage statistics for learning user patterns
    /// </summary>
    public class UsageStats
    {
        private readonly List<DateTime> _usageTimes = new();

        public int UsageCount { get; private set; }
        public DateTime LastUsed { get; private set; }
        public TimeSpan AverageInterval { get; private set; }

        public void IncrementUsage()
        {
            UsageCount++;
            LastUsed = DateTime.UtcNow;
            _usageTimes.Add(LastUsed);

            // Keep only last 10 usage times for average calculation
            if (_usageTimes.Count > 10)
            {
                _usageTimes.RemoveAt(0);
            }

            // Calculate average interval
            if (_usageTimes.Count > 1)
            {
                var intervals = new List<TimeSpan>();
                for (int i = 1; i < _usageTimes.Count; i++)
                {
                    intervals.Add(_usageTimes[i] - _usageTimes[i - 1]);
                }
                
                var totalTicks = intervals.Sum(ts => ts.Ticks);
                AverageInterval = new TimeSpan(totalTicks / intervals.Count);
            }
        }

        public bool IsFrequentlyUsed => UsageCount > 5 && AverageInterval < TimeSpan.FromMinutes(5);
    }

    /// <summary>
    /// LRU Cache for performance optimization
    /// </summary>
    public class LRUCache<TKey, TValue> where TKey : notnull
    {
        private readonly int _capacity;
        private readonly Dictionary<TKey, LinkedListNode<CacheItem>> _cache;
        private readonly LinkedList<CacheItem> _lruList;

        public LRUCache(int capacity)
        {
            _capacity = capacity;
            _cache = new Dictionary<TKey, LinkedListNode<CacheItem>>();
            _lruList = new LinkedList<CacheItem>();
        }

        public int Count => _cache.Count;

        public bool TryGetValue(TKey key, out TValue value)
        {
            if (_cache.TryGetValue(key, out var node))
            {
                // Move to front (most recently used)
                _lruList.Remove(node);
                _lruList.AddFirst(node);
                
                value = node.Value.Value;
                return true;
            }

            value = default(TValue)!;
            return false;
        }

        public void Set(TKey key, TValue value)
        {
            if (_cache.TryGetValue(key, out var existingNode))
            {
                // Update existing
                existingNode.Value.Value = value;
                _lruList.Remove(existingNode);
                _lruList.AddFirst(existingNode);
            }
            else
            {
                // Add new
                if (_cache.Count >= _capacity)
                {
                    // Remove least recently used
                    var lru = _lruList.Last!;
                    _lruList.RemoveLast();
                    _cache.Remove(lru.Value.Key);
                }

                var newItem = new CacheItem { Key = key, Value = value };
                var newNode = new LinkedListNode<CacheItem>(newItem);
                _lruList.AddFirst(newNode);
                _cache[key] = newNode;
            }
        }

        public void Clear()
        {
            _cache.Clear();
            _lruList.Clear();
        }

        private class CacheItem
        {
            public TKey Key { get; set; } = default(TKey)!;
            public TValue Value { get; set; } = default(TValue)!;
        }
    }

    /// <summary>
    /// Smart pattern analysis result
    /// </summary>
    public class SmartPatternResult
    {
        public string Pattern { get; set; } = "";
        public PatternType Type { get; set; }
        public int Confidence { get; set; } // 0-100
        public string DisplayName { get; set; } = "";
        public bool IsDoublePress { get; set; }
        public TimeSpan AnalysisTime { get; set; }
    }

    /// <summary>
    /// Pattern types for smart classification
    /// </summary>
    public enum PatternType
    {
        SingleKey,
        SingleModifier,
        DoublePress,
        Combination,
        Complex
    }
}
