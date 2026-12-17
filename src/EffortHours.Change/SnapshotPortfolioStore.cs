using System.Text;
using System.Text.Json;
using EffortHours.Contracts;
using EffortHours.Contracts.V1;

namespace EffortHours.Change;

public sealed class SnapshotPortfolioStore(string directory, long maximumBytes = 512L * 1024 * 1024) : IDisposable
{
    private static readonly System.Buffers.SearchValues<char> s_myChars = System.Buffers.SearchValues.Create("0123456789abcdef");

    public string DirectoryPath { get; } = Path.GetFullPath(directory);
    private readonly Dictionary<string, SnapshotMeasurementReceipt> _imported = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SnapshotStoredBinding> _previewBindings = new(StringComparer.Ordinal);
    private readonly Lock _writeGate = new();
    private readonly SemaphoreSlim _ioGate = new(1, 1);
    private long _reservedBytes;
    private long? _retainedBytes;
    private int _invalidations;
    public int Invalidations => Volatile.Read(ref _invalidations);

    public void Dispose() => _ioGate.Dispose();

    public async Task<FileStream> AcquireLockAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(DirectoryPath);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            return await Task.FromResult(new FileStream(Path.Combine(DirectoryPath, "run.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None)).ConfigureAwait(false);
        }
        catch (IOException) { throw new InvalidOperationException("Another snapshot portfolio run holds the checkpoint lock."); }
    }

    public async Task<T?> LoadAsync<T>(string kind, string key, CancellationToken cancellationToken) where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (kind == "bindings" && typeof(T) == typeof(SnapshotStoredBinding) && _previewBindings.TryGetValue(key, out SnapshotStoredBinding? preview))
            return (T)(object)preview;
        string path = EntryPath(kind, key);
        if (!File.Exists(path)) return null;
        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (new FileInfo(path).Length > 32 * 1024 * 1024) throw new InvalidDataException("Checkpoint entry exceeds its byte budget.");
            string json = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            if (typeof(T) == typeof(SnapshotMeasurementReceipt) &&
                !ContractSchemaValidator.Validate("snapshot-measurement-receipt.schema.json", json).IsValid)
                throw new InvalidDataException("Checkpoint receipt failed schema validation.");
            T value = ContractJson.Deserialize<T>(json);
            if (value is SnapshotMeasurementReceipt receipt) SnapshotPortfolioValidation.Validate(receipt);
            if (value is SnapshotReceiptReference reference && (reference.ReceiptId is null ||
                reference.ReceiptId.Length != 71 || !reference.ReceiptId.StartsWith("sha256:", StringComparison.Ordinal) ||
                reference.ReceiptId.AsSpan(7).ContainsAnyExcept(s_myChars)))
                throw new InvalidDataException("Checkpoint measurement reference is incomplete or corrupt.");
            if (value is SnapshotStoredBinding binding && (binding.Areas is null || binding.WholeReceiptId is null || binding.Digest != BindingDigest(binding)))
                throw new InvalidDataException("Checkpoint binding failed integrity validation.");
            return value;
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidDataException)
        {
            Interlocked.Increment(ref _invalidations);
            return null;
        }
        finally { _ioGate.Release(); }
    }

    public async Task SaveAsync<T>(string kind, string key, T value, CancellationToken cancellationToken)
    {
        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { await SaveCoreAsync(kind, key, value, cancellationToken).ConfigureAwait(false); }
        finally { _ioGate.Release(); }
    }

    private async Task SaveCoreAsync<T>(string kind, string key, T value, CancellationToken cancellationToken)
    {
        string json = ContractJson.SerializeDocument(value);
        long bytes = Encoding.UTF8.GetByteCount(json);
        string path = EntryPath(kind, key);
        long prior;
        lock (_writeGate)
        {
            // One enumeration per store; later entry and artifact writes adjust the total incrementally.
            _retainedBytes ??= Directory.Exists(DirectoryPath) ? Directory.EnumerateFiles(DirectoryPath, "*.json", SearchOption.AllDirectories)
                .Sum(p => new FileInfo(p).Length) : 0;
            prior = File.Exists(path) ? new FileInfo(path).Length : 0;
            if (bytes > 32 * 1024 * 1024 || _retainedBytes.Value + _reservedBytes + bytes - prior > maximumBytes)
                throw new InvalidOperationException("Checkpoint byte budget exhausted; preserve receipts and choose a larger explicit budget.");
            _reservedBytes += bytes;
        }
        bool written = false;
        try
        {
            await AtomicWriteAsync(path, json, cancellationToken).ConfigureAwait(false);
            written = true;
        }
        finally
        {
            lock (_writeGate)
            {
                _reservedBytes -= bytes;
                if (written) _retainedBytes += bytes - prior;
            }
        }
    }

    /// <summary>Accounts bytes written or evicted under this checkpoint by another writer (the artifact store).</summary>
    public void AccountRetainedBytes(long delta)
    {
        lock (_writeGate)
            if (_retainedBytes is not null) _retainedBytes += delta;
    }

    /// <summary>Retained checkpoint bytes as currently accounted (null until the first save measures the directory).</summary>
    public long? RetainedBytes
    {
        get { lock (_writeGate) return _retainedBytes; }
    }

    public async Task<SnapshotMeasurementReceipt?> ReceiptAsync(string id, CancellationToken cancellationToken)
    {
        if (_imported.TryGetValue(id, out SnapshotMeasurementReceipt? receipt)) return receipt;
        return await LoadAsync<SnapshotMeasurementReceipt>("receipts", id, cancellationToken).ConfigureAwait(false);
    }

    public async Task ImportAsync(SnapshotPortfolioReport report, CancellationToken cancellationToken)
    {
        SnapshotPortfolioValidation.Validate(report);
        foreach (SnapshotMeasurementReceipt receipt in report.Receipts)
        {
            _imported[receipt.Id] = receipt;
            await SaveAsync("receipts", receipt.Id, receipt, cancellationToken).ConfigureAwait(false);
            string key = MeasurementKey(receipt.InputDigest, receipt.Measurement, receipt.SelectedFileCount, receipt.ContextFileCount, receipt.Exclusion,
                receipt.SourceEntries);
            await SaveAsync("measurements", key, new SnapshotReceiptReference(receipt.Id), cancellationToken).ConfigureAwait(false);
        }
    }

    public void PreviewImport(SnapshotPortfolioReport report)
    {
        SnapshotPortfolioValidation.Validate(report);
        foreach (SnapshotMeasurementReceipt receipt in report.Receipts) _imported[receipt.Id] = receipt;
        foreach (SnapshotProjectResult project in report.Projects)
            foreach (SnapshotPeriodResult period in project.Periods.Where(p => p.WholeReceiptId is not null))
            {
                SnapshotMeasurementReceipt whole = _imported[period.WholeReceiptId!];
                string key = SnapshotPortfolioRunner.BindingKey(period.CommitObjectId!, whole.Measurement, "");
                SnapshotStoredBinding binding = new(key, "", whole.Id, []);
                _previewBindings[key] = binding with { Digest = BindingDigest(binding) };
            }
    }

    // Excluded counts/bytes are receipt content, so the same admitted input with a different excluded remainder
    // gets its own receipt. Without exclusion the key is unchanged from earlier producers.
    // Skipped submodules are receipt content too; links are already archive files bound by the input digest.
    public static string MeasurementKey(string inputDigest, MeasurementIdentity identity, int selected, int context,
        SnapshotExclusionSummary? exclusion = null, SnapshotSourceEntrySummary? sourceEntries = null) =>
        (exclusion, sourceEntries) switch
        {
            (null, null) => SnapshotMeasurementIdentity.Digest(new { inputDigest, identity, selected, context }),
            (_, null) => SnapshotMeasurementIdentity.Digest(new { inputDigest, identity, selected, context, exclusion }),
            _ => SnapshotMeasurementIdentity.Digest(new { inputDigest, identity, selected, context, exclusion, sourceEntries }),
        };
    public static string BindingDigest(SnapshotStoredBinding binding) => SnapshotMeasurementIdentity.Digest(binding with { Digest = "" });

    public static async Task AtomicWriteAsync(string path, string text, CancellationToken cancellationToken,
        int maximumBytes = 32 * 1024 * 1024)
    {
        if (Encoding.UTF8.GetByteCount(text) > maximumBytes) throw new InvalidOperationException("Output byte budget exceeded.");
        string full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        string temporary = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            await SnapshotAtomicReplacement.ReplaceAsync(temporary, full, cancellationToken).ConfigureAwait(false);
        }
        finally { File.Delete(temporary); }
    }

    private string EntryPath(string kind, string key) => Path.Combine(DirectoryPath, kind,
        SnapshotMeasurementIdentity.Digest(key)[7..] + ".json");
}

public sealed record SnapshotReceiptReference(string ReceiptId);
public sealed record SnapshotStoredBinding(string Key, string Digest, string WholeReceiptId,
    IReadOnlyList<SnapshotAreaResult> Areas);
