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
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string input = root.CreateSubdirectory("input").FullName;
            string file = Path.Combine(input, "sample.txt");
            string stored = Path.Combine(root.FullName, "hash.txt");
            await File.WriteAllTextAsync(file, "sample", cancellationToken);
            var first = await _util.CheckForHashDifferences(root.FullName, file, "hash.txt", cancellationToken);
            await Assert.That(first.needsUpdate).IsTrue();
            await File.WriteAllTextAsync(stored, first.newHash + "\n", cancellationToken);
            var same = await _util.CheckForHashDifferences(root.FullName, file, "hash.txt", cancellationToken);
            await Assert.That(same.needsUpdate).IsFalse();

            var folder = await _util.CheckForHashDifferencesOfDirectory(root.FullName, input, "hash.txt", cancellationToken);
            await File.WriteAllTextAsync(stored, folder.newHash, cancellationToken);
            var match = await _util.CheckForHashDifferencesOfDirectory(root.FullName, input, "hash.txt", cancellationToken);
            await Assert.That(match.needsUpdate).IsFalse();
            await File.WriteAllTextAsync(file, "changed", cancellationToken);
            var changed = await _util.CheckForHashDifferencesOfDirectory(root.FullName, input, "hash.txt", cancellationToken);
            await Assert.That(changed.needsUpdate).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
