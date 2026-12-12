using System.Buffers;

namespace BoringAvatarsSharp.Tests;

internal sealed class RotatingBufferWriter : IBufferWriter<byte>
{
    private readonly ArrayBufferWriter<byte> _output = new();
    private byte[] _current = [];

    public ReadOnlySpan<byte> WrittenSpan => _output.WrittenSpan;
    public int BufferRequests { get; private set; }
    public int AdvanceCalls { get; private set; }
    public int FirstAdvanceCount { get; private set; }
    public int FailOnBufferRequest { get; init; }
    public int FailOnAdvance { get; init; }
    public int LargestSizeHint { get; private set; }

    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
        BufferRequests++;
        if (BufferRequests == FailOnBufferRequest)
            throw new IOException("Buffer request failed.");
        LargestSizeHint = Math.Max(LargestSizeHint, sizeHint);
        _current = new byte[Math.Max(sizeHint, 1)];
        return _current;
    }

    public Span<byte> GetSpan(int sizeHint = 0) => GetMemory(sizeHint).Span;

    public void Advance(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _current.Length);
        AdvanceCalls++;
        if (AdvanceCalls == FailOnAdvance)
            throw new IOException("Advance failed.");
        if (AdvanceCalls == 1)
            FirstAdvanceCount = count;
        _output.Write(_current.AsSpan(0, count));
        // Poison returned memory to detect use of a span after Advance.
        _current.AsSpan().Fill(0xFF);
        _current = [];
    }
}

internal sealed class SharedBufferWriter(byte[] shared, bool afterFirst) : IBufferWriter<byte>
{
    public int WrittenCount { get; private set; }

    public Memory<byte> GetMemory(int sizeHint = 0) =>
        afterFirst && WrittenCount == 0 ? new byte[sizeHint] : shared;

    public Span<byte> GetSpan(int sizeHint = 0) => GetMemory(sizeHint).Span;

    public void Advance(int count) => WrittenCount += count;
}

internal sealed class FailingBufferWriter : IBufferWriter<byte>
{
    public Memory<byte> GetMemory(int sizeHint = 0) => throw new IOException("Destination failed.");

    public Span<byte> GetSpan(int sizeHint = 0) => throw new IOException("Destination failed.");

    public void Advance(int count) => throw new IOException("Destination failed.");
}
