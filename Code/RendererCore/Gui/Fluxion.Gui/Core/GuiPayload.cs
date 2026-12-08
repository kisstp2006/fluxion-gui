// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.InteropServices;

namespace Fluxion.Gui;

/// <summary>
/// The data a drag and drop carries from its source to its target: bytes with a type name of the application's choice, copied when the source
/// sets them. <see cref="Gui.AcceptDragDropPayload"/> gives it to the target.
/// </summary>
public sealed class GuiPayload
{
    private byte[] _data = [];

    /// <summary>The type the source gave, such as "COLOR" or "ASSET".</summary>
    public string DataType { get; private set; } = string.Empty;

    /// <summary>The bytes of the payload.</summary>
    public ReadOnlySpan<byte> Data => _data.AsSpan(0, DataSize);

    /// <summary>The number of bytes.</summary>
    public int DataSize { get; private set; }

    /// <summary>The id of the source item.</summary>
    public uint SourceId { get; internal set; }

    /// <summary>The id of what the source item was declared in.</summary>
    public uint SourceParentId { get; internal set; }

    /// <summary>The frame the source last set the data in, -1 before it did.</summary>
    public int DataFrameCount { get; internal set; } = -1;

    /// <summary>True while the payload is over the target that accepts it, before the mouse button is released.</summary>
    public bool Preview { get; internal set; }

    /// <summary>True in the frame the payload is dropped on the target.</summary>
    public bool Delivery { get; internal set; }

    /// <summary>True when the source set data of the type.</summary>
    public bool IsDataType(ReadOnlySpan<char> type) => DataFrameCount != -1 && type.SequenceEqual(DataType);

    /// <summary>The data as a value that <see cref="Gui.SetDragDropPayload{T}(string, in T, GuiCond)"/> set.</summary>
    public T Read<T>() where T : unmanaged => MemoryMarshal.Read<T>(Data);

    /// <summary>The data as text that <see cref="Gui.SetDragDropPayload(string, ReadOnlySpan{char}, GuiCond)"/> set.</summary>
    public ReadOnlySpan<char> Text => MemoryMarshal.Cast<byte, char>(Data);

    internal void SetData(string type, ReadOnlySpan<byte> data)
    {
        if (_data.Length < data.Length)
            _data = new byte[int.Max(data.Length, _data.Length * 2)];
        data.CopyTo(_data);
        (DataType, DataSize) = (type, data.Length);
    }

    internal void Clear()
    {
        (DataType, DataSize, SourceId, SourceParentId, DataFrameCount, Preview, Delivery) = (string.Empty, 0, 0, 0, -1, false, false);
    }
}
