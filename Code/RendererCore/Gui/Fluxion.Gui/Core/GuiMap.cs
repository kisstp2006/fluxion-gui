// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.InteropServices;

namespace Fluxion.Gui;

/// <summary>Values by key, reached by reference: what the UI keeps per id, window and table from frame to frame.</summary>
public sealed class GuiMap<TKey, TValue> : IDisposable
    where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _items = [];

    /// <summary>The number of keys.</summary>
    public int Count => _items.Count;

    /// <summary>True when there are no keys.</summary>
    public bool IsEmpty => _items.Count == 0;

    /// <summary>The value of <paramref name="key"/> by reference; a missing key is added with a default value.</summary>
    public ref TValue this[TKey key] => ref FindOrAdd(key, out _);

    /// <summary>Sets the value of <paramref name="key"/>; true when the key was there and its value was replaced.</summary>
    public bool Insert(TKey key, TValue value)
    {
        FindOrAdd(key, out var existed) = value;
        return existed;
    }

    /// <summary>The value of <paramref name="key"/> by reference; a missing key is added with a default value. Valid until a key is added
    /// or removed.</summary>
    public ref TValue FindOrAdd(TKey key, out bool existed) => ref CollectionsMarshal.GetValueRefOrAddDefault(_items, key, out existed)!;

    /// <summary>Reads the value of <paramref name="key"/>; false when the key is not there.</summary>
    public bool TryGetValue(TKey key, out TValue value) => _items.TryGetValue(key, out value!);

    /// <summary>True when <paramref name="key"/> is there.</summary>
    public bool Contains(TKey key) => _items.ContainsKey(key);

    /// <summary>Removes <paramref name="key"/>; true when it was there.</summary>
    public bool Remove(TKey key) => _items.Remove(key);

    /// <summary>Removes <paramref name="key"/> and gives its value; true when it was there.</summary>
    public bool Remove(TKey key, out TValue value) => _items.Remove(key, out value!);

    /// <summary>Removes every key and keeps the memory.</summary>
    public void Clear() => _items.Clear();

    /// <summary>Removes every key.</summary>
    public void Dispose() => _items.Clear();

    /// <summary>The keys and their values, in no order.</summary>
    public Dictionary<TKey, TValue>.Enumerator GetEnumerator() => _items.GetEnumerator();
}
