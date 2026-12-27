using Soenneker.Managers.HashChecking.Abstract;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using Microsoft.Extensions.Logging;
using Soenneker.Utils.File.Abstract;
using Soenneker.Extensions.ValueTask;
using Soenneker.Hashing.Blake3.Files.Abstract;

namespace Soenneker.Managers.HashChecking;

/// <inheritdoc cref="IHashCheckingManager" />
public sealed class HashCheckingManager : IHashCheckingManager
{
    private readonly ILogger<HashCheckingManager> _logger;
    private readonly IFileUtil _fileUtil;
    private readonly IBlake3FileUtil _blake3FileUtil;

    public HashCheckingManager(ILogger<HashCheckingManager> logger, IFileUtil fileUtil, IBlake3FileUtil blake3FileUtil)
    {
        _logger = logger;
        _fileUtil = fileUtil;
        _blake3FileUtil = blake3FileUtil;
    }

    public async ValueTask<(bool needsUpdate, string newHash)> CheckForHashDifferences(string gitDirectory, string filePath, string hashFileName,
        CancellationToken cancellationToken = default)
    {
        // Attempt to read the old hash
        string hashFilePath = GetPathWithin(gitDirectory, hashFileName);

        string newHash = await _blake3FileUtil.HashFile(filePath, cancellationToken).NoSync();

        if (!await _fileUtil.Exists(hashFilePath, cancellationToken).NoSync())
        {
            _logger.LogDebug("Hash file does not exist, proceeding to update...");
            return (true, newHash);
        }

        string? oldHash = await _fileUtil.TryRead(hashFilePath, true, cancellationToken).NoSync();

        if (oldHash == null)
        {
            _logger.LogDebug("Could not read hash from repository, proceeding to update...");
            return (true, newHash);
        }

        // Compare old vs new
        if (HashesMatch(oldHash, newHash))
        {
            _logger.LogInformation("Hashes are equal, no need to update, exiting...");
            return (false, newHash);
        }

        return (true, newHash);
    }

    public async ValueTask<(bool needsUpdate, string newHash)> CheckForHashDifferencesOfDirectory(string gitDirectory, string inputDirectory,
        string hashFileName, CancellationToken cancellationToken = default)
    {
        string hashFilePath = GetPathWithin(gitDirectory, hashFileName);

        string? oldHash = null;

        if (!await _fileUtil.Exists(hashFilePath, cancellationToken).NoSync())
        {
            _logger.LogDebug("Hash file does not exist, hashing directory");
        }
        else
        {
            oldHash = await _fileUtil.TryRead(hashFilePath, true, cancellationToken).NoSync();
        }

        string newHash = await _blake3FileUtil.HashDirectoryToAggregateString(inputDirectory, cancellationToken).NoSync();

        if (oldHash == null)
        {
            _logger.LogDebug("Could not read hash from repository, proceeding to update...");
            return (true, newHash);
        }

        if (HashesMatch(oldHash, newHash))
        {
            _logger.LogInformation("Hashes are equal, no need to update, exiting...");
            return (false, newHash);
        }

        return (true, newHash);
    }

    private static bool HashesMatch(string storedHash, string? hash) =>
        hash is not null && storedHash.AsSpan().Trim().SequenceEqual(hash.AsSpan());

    private static string GetPathWithin(string rootDirectory, string relativePath)
    {
        string root = Path.GetFullPath(rootDirectory);
        string candidate = Path.GetFullPath(relativePath, root);
        ReadOnlySpan<char> prefix = Path.TrimEndingDirectorySeparator(root.AsSpan());
        if (candidate.Length <= prefix.Length || candidate[prefix.Length] != Path.DirectorySeparatorChar ||
            !candidate.AsSpan().StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new System.InvalidOperationException("Hash file must be located within the Git directory.");

        return candidate;
    }
}
