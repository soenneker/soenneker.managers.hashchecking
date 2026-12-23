using Soenneker.Utils.Directory.Abstract;
using Soenneker.Utils.File.Abstract;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Managers.HashChecking.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Managers.HashChecking.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class HashCheckingManagerTests : HostedUnitTest
{
    private readonly IHashCheckingManager _util;

    public HashCheckingManagerTests(Host host) : base(host)
    {
        _util = Resolve<IHashCheckingManager>(true);
    }

    [Test]
    public async Task File_and_directory_hashes_round_trip(CancellationToken cancellationToken)
    {
        var directories = Resolve<IDirectoryUtil>(true);
        var files = Resolve<IFileUtil>(true);
        string root = await directories.CreateTempDirectory(cancellationToken);
        try
        {
            string input = Path.Combine(root, "input");
            await directories.Create(input, cancellationToken: cancellationToken);
            string file = Path.Combine(input, "sample.txt");
            string stored = Path.Combine(root, "hash.txt");
            await files.Write(file, "sample", cancellationToken: cancellationToken);
            var first = await _util.CheckForHashDifferences(root, file, "hash.txt", cancellationToken);
            await Assert.That(first.needsUpdate).IsTrue();
            await files.Write(stored, first.newHash + "\n", cancellationToken: cancellationToken);
            var same = await _util.CheckForHashDifferences(root, file, "hash.txt", cancellationToken);
            await Assert.That(same.needsUpdate).IsFalse();

            var folder = await _util.CheckForHashDifferencesOfDirectory(root, input, "hash.txt", cancellationToken);
            await files.Write(stored, folder.newHash, cancellationToken: cancellationToken);
            var match = await _util.CheckForHashDifferencesOfDirectory(root, input, "hash.txt", cancellationToken);
            await Assert.That(match.needsUpdate).IsFalse();
            await files.Write(file, "changed", cancellationToken: cancellationToken);
            var changed = await _util.CheckForHashDifferencesOfDirectory(root, input, "hash.txt", cancellationToken);
            await Assert.That(changed.needsUpdate).IsTrue();
        }
        finally
        {
            await directories.Delete(root);
        }
    }
}
