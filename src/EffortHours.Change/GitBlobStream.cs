using System.Diagnostics;

namespace EffortHours.Change;

/// <summary>
/// Read-only stream over one Git blob (<c>git cat-file blob</c>). Used for large archive entries whose archived bytes
/// were proven identical to their blob, so they need not stay in memory. Nothing is written to any repository.
/// </summary>
internal sealed class GitBlobStream : Stream
{
    private readonly Process _process;
    private readonly Stream _output;
    private readonly Task<string> _stderr;
    private readonly long _length;
    private long _position;
    private bool _completed;

    public GitBlobStream(string repositoryPath, string objectId, long length)
    {
        _process = ExternalCommand.Start("git", repositoryPath, ["cat-file", "blob", objectId]);
        _process.StandardInput.Close();
        _output = _process.StandardOutput.BaseStream;
        _stderr = _process.StandardError.ReadToEndAsync();
        _length = length;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => _length;

    public override long Position
    {
        get => _position;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        int read = _output.Read(buffer);
        return Complete(read);
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int read = await _output.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        return Complete(read);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    private int Complete(int read)
    {
        _position += read;
        if (read > 0 || _completed)
        {
            return read;
        }

        _completed = true;
        _process.WaitForExit();
        if (_process.ExitCode != 0 || _position != _length)
        {
            throw new IOException($"Git could not read a deferred archive blob: {_stderr.GetAwaiter().GetResult().Trim()}");
        }

        return 0;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (!_completed)
            {
                ExternalCommand.Kill(_process);
            }

            _process.Dispose();
        }

        base.Dispose(disposing);
    }
}
