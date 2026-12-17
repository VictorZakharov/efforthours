using System.ComponentModel;
using System.Diagnostics;

namespace EffortHours.Change;

internal static partial class ExternalCommand
{
    /// <summary>
    /// Runs a command and lets the caller consume its standard output as a stream, so output size is bounded by
    /// what the consumer retains rather than by a fixed buffer. Unconsumed output is drained; the process is killed
    /// on failure or cancellation, and a nonzero exit fails after consumption.
    /// </summary>
    public static async Task<T> RunBinaryStreamingAsync<T>(
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        Func<Stream, CancellationToken, Task<T>> consumeStandardOutput,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(consumeStandardOutput);
        using Process process = Start(executable, workingDirectory, arguments);
        process.StandardInput.Close();
        Task<string> stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        T result;
        try
        {
            Stream output = process.StandardOutput.BaseStream;
            result = await consumeStandardOutput(output, cancellationToken).ConfigureAwait(false);
            await output.CopyToAsync(Stream.Null, cancellationToken).ConfigureAwait(false);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryKill(process);
            throw;
        }

        string error = (await stderr.ConfigureAwait(false)).Trim();
        if (process.ExitCode != 0)
        {
            throw new ExternalCommandException(
                executable,
                process.ExitCode,
                error.Length == 0
                    ? $"'{executable}' exited with code {process.ExitCode}."
                    : $"'{executable}' failed: {error}");
        }

        return result;
    }

    /// <summary>Starts a command whose standard output the caller reads; the caller owns the process.</summary>
    internal static Process Start(string executable, string workingDirectory, IReadOnlyList<string> arguments)
    {
        Process process = new() { StartInfo = CreateStartInfo(executable, workingDirectory, arguments) };
        try
        {
            if (!process.Start())
            {
                throw new ExternalCommandException(
                    executable,
                    null,
                    $"Could not start required executable '{executable}'.");
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException and not
            ExternalCommandException)
        {
            process.Dispose();
            throw new ExternalCommandException(
                executable,
                null,
                $"Could not start required executable '{executable}': {exception.Message}",
                exception);
        }
        catch
        {
            process.Dispose();
            throw;
        }

        return process;
    }

    internal static void Kill(Process process) => TryKill(process);
}
