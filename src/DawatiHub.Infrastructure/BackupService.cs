using System.Globalization;
using System.Security.Cryptography;
using DawatiHub.Application;
using Microsoft.Data.Sqlite;

namespace DawatiHub.Infrastructure;

public sealed record BackupInfo(
    string Path,
    string FileName,
    DateTimeOffset CreatedAt,
    long SizeBytes,
    string Sha256,
    bool IntegrityOk);

/// <summary>
/// Versioned, checksummed, verified local snapshots. Replaces the legacy
/// <c>del marriage.zip &amp;&amp; pkzip &amp;&amp; copy a:</c> script entirely.
/// </summary>
public sealed class BackupService
{
    private readonly string _databasePath;
    private readonly string _backupDirectory;

    public BackupService(string databasePath, string backupDirectory)
    {
        _databasePath = Path.GetFullPath(databasePath);
        _backupDirectory = Path.GetFullPath(backupDirectory);
    }

    public string BackupDirectory => _backupDirectory;

    public async Task<BackupInfo> CreateAsync(string? label = null, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_backupDirectory);

        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var safeLabel = string.IsNullOrWhiteSpace(label) ? string.Empty : "-" + Sanitize(label);
        var fileName = $"dawati-{stamp}{safeLabel}.db";
        var target = Path.Combine(_backupDirectory, fileName);

        await using (var source = new SqliteConnection($"Data Source={_databasePath};Mode=ReadOnly;Pooling=False"))
        await using (var destination = new SqliteConnection($"Data Source={target};Mode=ReadWriteCreate;Pooling=False"))
        {
            await source.OpenAsync(cancellationToken);
            await destination.OpenAsync(cancellationToken);
            source.BackupDatabase(destination);
        }

        var hash = ComputeSha256(target);
        await File.WriteAllTextAsync(
            target + ".sha256",
            $"{hash}  {fileName}{Environment.NewLine}created={DateTimeOffset.UtcNow:O}{Environment.NewLine}",
            cancellationToken);

        var integrity = await VerifyAsync(target, cancellationToken);
        return new BackupInfo(target, fileName, File.GetCreationTimeUtc(target), new FileInfo(target).Length, hash, integrity.Ok);
    }

    public Task<IReadOnlyList<BackupInfo>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_backupDirectory))
        {
            return Task.FromResult<IReadOnlyList<BackupInfo>>(Array.Empty<BackupInfo>());
        }

        var items = new List<BackupInfo>();
        foreach (var file in Directory.EnumerateFiles(_backupDirectory, "*.db").OrderByDescending(f => f))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hash = ComputeSha256(file);
            var sidecar = file + ".sha256";
            var recorded = File.Exists(sidecar) ? File.ReadAllText(sidecar).Split(' ')[0].Trim() : string.Empty;
            items.Add(new BackupInfo(
                file,
                Path.GetFileName(file),
                File.GetCreationTimeUtc(file),
                new FileInfo(file).Length,
                hash,
                recorded.Length == 0 || string.Equals(recorded, hash, StringComparison.OrdinalIgnoreCase)));
        }

        return Task.FromResult<IReadOnlyList<BackupInfo>>(items);
    }

    public async Task<StoreIntegrity> VerifyAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(backupPath))
        {
            return new StoreIntegrity(false, "missing");
        }

        try
        {
            await using var connection = new SqliteConnection($"Data Source={backupPath};Mode=ReadOnly;Pooling=False");
            await connection.OpenAsync(cancellationToken);

            await using var integrity = connection.CreateCommand();
            integrity.CommandText = "PRAGMA integrity_check;";
            var result = Convert.ToString(await integrity.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? string.Empty;

            await using var foreign = connection.CreateCommand();
            foreign.CommandText = "SELECT COUNT(*) FROM pragma_foreign_key_check;";
            var violations = Convert.ToInt64(await foreign.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);

            return new StoreIntegrity(
                string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase) && violations == 0,
                $"integrity_check={result}; foreign_key_violations={violations}");
        }
        catch (Exception ex)
        {
            return new StoreIntegrity(false, ex.GetType().Name);
        }
    }

    /// <summary>
    /// Restores a verified snapshot. The current database is first copied to a
    /// <c>before-restore</c> file, so a restore is itself reversible.
    /// </summary>
    public async Task<string> RestoreAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(backupPath))
        {
            throw new FileNotFoundException("Backup not found.", backupPath);
        }

        var integrity = await VerifyAsync(backupPath, cancellationToken);
        if (!integrity.Ok)
        {
            throw new InvalidOperationException($"Backup failed integrity verification: {integrity.Details}");
        }

        Directory.CreateDirectory(_backupDirectory);
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var safety = Path.Combine(_backupDirectory, $"before-restore-{stamp}.db");
        if (File.Exists(_databasePath))
        {
            File.Copy(_databasePath, safety, overwrite: true);
        }

        var temp = _databasePath + ".restore-tmp";
        File.Copy(backupPath, temp, overwrite: true);

        // Remove stale write-ahead files so the restored image is authoritative.
        foreach (var suffix in new[] { "-wal", "-shm" })
        {
            var side = _databasePath + suffix;
            if (File.Exists(side))
            {
                File.Delete(side);
            }
        }

        File.Move(temp, _databasePath, overwrite: true);
        return safety;
    }

    public static string ComputeSha256(string path)
    {
        using var stream = File.OpenRead(path);
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.Trim().Select(c => invalid.Contains(c) ? '-' : c).ToArray();
        var result = new string(chars);
        return result.Length > 40 ? result[..40] : result;
    }
}
