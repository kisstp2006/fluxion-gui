// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.CompilerServices;

namespace Fluxion.Gui;

/// <summary>
/// A growable array that keeps its memory: the elements by reference and as a span, and once it has grown to what a frame needs, adding and
/// clearing allocate nothing. The vertices, indices and commands of the draw data are kept in these.
/// </summary>
public sealed class GuiList<T> : IDisposable
{
    private const int FirstCapacity = 8;
    private const int GrowthFactor = 2;

    private T[] _items = [];
    private int _count;

    /// <summary>An empty list.</summary>
    public GuiList()
    {
    }

    /// <summary>A list with copies of <paramref name="items"/>.</summary>
    public GuiList(ReadOnlySpan<T> items) => AddRange(items);

    /// <summary>The number of elements.</summary>
    public int Count => _count;

    /// <summary>True when there are no elements.</summary>
    public bool IsEmpty => _count == 0;

    /// <summary>How many elements fit before the list allocates again.</summary>
    public int Capacity => _items.Length;

    /// <summary>The element at <paramref name="index"/>, by reference.</summary>
    public ref T this[int index] => ref AsSpan()[index];

    /// <summary>The elements as a span; valid until the list grows.</summary>
    public Span<T> AsSpan() => new(_items, 0, _count);

    /// <summary>Enumerates the elements by reference.</summary>
    public Span<T>.Enumerator GetEnumerator() => AsSpan().GetEnumerator();

    /// <summary>Appends an element; it may be one of this list.</summary>
    public void Add(in T value)
    {
        var copy = value;
        if (_count == _items.Length)
            Grow(_count + 1);
        _items[_count++] = copy;
    }

    /// <summary>Appends a default element and returns it, to fill in place.</summary>
    public ref T AddDefault()
    {
        if (_count == _items.Length)
            Grow(_count + 1);
        _items[_count] = default!;
        return ref _items[_count++];
    }

    /// <summary>Appends copies of <paramref name="values"/>, which may be elements of this list.</summary>
    public void AddRange(ReadOnlySpan<T> values)
    {
        if (values.Overlaps(_items))
            values = values.ToArray();
        Reserve(_count + values.Length);
        values.CopyTo(_items.AsSpan(_count));
        _count += values.Length;
    }

    /// <summary>Removes the last <paramref name="count"/> elements.</summary>
    public void RemoveLast(int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _count);
        Shrink(_count - count);
    }

    /// <summary>The last element, by reference.</summary>
    public ref T Last() => ref this[_count - 1];

    /// <summary>Inserts <paramref name="value"/> at <paramref name="index"/>, moving the later elements back.</summary>
    public void Insert(int index, in T value)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)index, (uint)_count, nameof(index));
        var copy = value;
        if (_count == _items.Length)
            Grow(_count + 1);
        _items.AsSpan(index, _count - index).CopyTo(_items.AsSpan(index + 1));
        _items[index] = copy;
        _count++;
    }

    /// <summary>Inserts <paramref name="values"/> at <paramref name="index"/>, moving the later elements back; the values may not come from this list.</summary>
    public void InsertRange(int index, ReadOnlySpan<T> values)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)index, (uint)_count, nameof(index));
        if (_count + values.Length > _items.Length)
            Grow(_count + values.Length);
        _items.AsSpan(index, _count - index).CopyTo(_items.AsSpan(index + values.Length));
        values.CopyTo(_items.AsSpan(index));
        _count += values.Length;
    }

    /// <summary>Removes <paramref name="count"/> elements at <paramref name="index"/>, moving the later ones forward.</summary>
    public void RemoveAt(int index, int count = 1)
    {
        var span = AsSpan();
        span[(index + count)..].CopyTo(span[index..]);
        Shrink(_count - count);
    }

    /// <summary>Removes <paramref name="count"/> elements at <paramref name="index"/> and fills the gap with the last ones: faster, but
    /// the order changes.</summary>
    public void RemoveAtSwapBack(int index, int count = 1)
    {
        var span = AsSpan();
        var moved = int.Min(count, _count - index - count);
        span.Slice(_count - moved, moved).CopyTo(span[index..]);
        Shrink(_count - count);
    }

    /// <summary>The index of the first element equal to <paramref name="value"/>, or -1.</summary>
    public int IndexOf(T value)
    {
        var span = AsSpan();
        for (var index = 0; index < span.Length; index++)
        {
            if (EqualityComparer<T>.Default.Equals(span[index], value))
                return index;
        }
        return -1;
    }

    /// <summary>True when an element equals <paramref name="value"/>.</summary>
    public bool Contains(T value) => IndexOf(value) >= 0;

    /// <summary>Changes the number of elements; new ones are default values.</summary>
    public void SetCount(int count)
    {
        if (count <= _count)
        {
            Shrink(count);
            return;
        }
        Reserve(count);
        _items.AsSpan(_count, count - _count).Clear();
        _count = count;
    }

    /// <summary>Grows to at least <paramref name="count"/> elements; never shrinks.</summary>
    public void EnsureCount(int count)
    {
        if (count > _count)
            SetCount(count);
    }

    /// <summary>Removes every element and keeps the memory.</summary>
    public void Clear() => Shrink(0);

    /// <summary>Makes room for at least <paramref name="capacity"/> elements.</summary>
    public void Reserve(int capacity)
    {
        if (capacity > _items.Length)
            Grow(capacity);
    }

    /// <summary>Sorts the elements.</summary>
    public void Sort<TComparer>(TComparer comparer)
        where TComparer : IComparer<T>
        => AsSpan().Sort(comparer);

    /// <summary>Lets go of the memory.</summary>
    public void Dispose()
    {
        Clear();
        _items = [];
    }

    private void Grow(int required)
    {
        var capacity = int.Max(required, int.Max(_items.Length * GrowthFactor, FirstCapacity));
        Array.Resize(ref _items, capacity);
    }

    private void Shrink(int count)
    {
        // Elements that hold references are cleared, so that what they point to can be collected.
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            _items.AsSpan(count, _count - count).Clear();
        _count = count;
    }
}
