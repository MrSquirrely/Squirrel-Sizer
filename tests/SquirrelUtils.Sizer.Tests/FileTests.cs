using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using Xunit;

namespace SquirrelUtils.Tests;

public sealed class FileTests : IDisposable {
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private readonly DirectoryInfo root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "SquirrelSizerTests-" + Guid.NewGuid().ToString("N")));

    public void Dispose() {
        root.Delete(true);
    }

    [Fact]
    public void PathAndFileInfoOverloadsAgree() {
        string path = CreateFile("a.bin", 2048);
        Assert.Equal("2 KB", Sizer.Suffix(path, provider: Invariant));
        Assert.Equal("2 Kilobytes", Sizer.SuffixName(path, provider: Invariant));
        Assert.Equal(Sizer.Suffix(path), new FileInfo(path).Suffix());
        Assert.Equal(Sizer.SuffixName(path), new FileInfo(path).SuffixName());
    }

    [Fact]
    public void AllSuffixAddsFilesTogether() {
        List<string> files = [CreateFile("a.bin", 1024), CreateFile("b.bin", 2048), CreateFile("c.bin", 1024)];
        Assert.Equal("4 KB", Sizer.AllSuffix(files, provider: Invariant));
        Assert.Equal("4 Kilobytes", Sizer.AllSuffixName(files, provider: Invariant));
    }

    [Fact]
    public void AllSuffixAcceptsAnySequence() {
        CreateFile("a.bin", 1024);
        CreateFile("b.bin", 2048);
        Assert.Equal("3 KB", Sizer.AllSuffix(Directory.EnumerateFiles(root.FullName), provider: Invariant));
        Assert.Equal("3 KB", Sizer.AllSuffix(root.EnumerateFiles(), provider: Invariant));
        Assert.Equal("3 Kilobytes", Sizer.AllSuffixName(root.EnumerateFiles(), provider: Invariant));
        Assert.Equal("0 bytes", Sizer.AllSuffix(Enumerable.Empty<string>(), provider: Invariant));
    }

    [Fact]
    public void AllSuffixHandlesTotalsAboveTwoGigabytes() {
        string path = Path.Combine(root.FullName, "big.bin");
        using (FileStream stream = File.Create(path)) {
            stream.SetLength(1024L * 1024 * 1024);
        }

        Assert.Equal("3 GB", Sizer.AllSuffix([path, path, path], provider: Invariant));
        Assert.Equal("3 Gigabytes", Sizer.AllSuffixName([path, path, path], provider: Invariant));
    }

    [Fact]
    public void NullArgumentsThrowWithTheCallersParameterName() {
        Assert.Throws<ArgumentNullException>("file", () => Sizer.Suffix((string)null!));
        Assert.Throws<ArgumentNullException>("file", () => Sizer.SuffixName((string)null!));
        Assert.Throws<ArgumentNullException>("file", () => ((FileInfo)null!).Suffix());
        Assert.Throws<ArgumentNullException>("file", () => ((FileInfo)null!).SuffixName());
        Assert.Throws<ArgumentNullException>("files", () => Sizer.AllSuffix((IEnumerable<string>)null!));
        Assert.Throws<ArgumentNullException>("files", () => Sizer.AllSuffixName((IEnumerable<FileInfo>)null!));
        Assert.Throws<ArgumentNullException>("directory", () => ((DirectoryInfo)null!).Suffix());
        Assert.Throws<ArgumentNullException>("file", () => Sizer.TrySuffix(null!, out _));
    }

    [Fact]
    public void NullEntryInListThrows() {
        List<string> files = [CreateFile("a.bin", 1024), null!];
        Assert.Throws<ArgumentException>("files", () => Sizer.AllSuffix(files));
    }

    [Fact]
    public void MissingFileThrows() {
        string missing = Path.Combine(root.FullName, "missing.bin");
        Assert.Throws<FileNotFoundException>(() => Sizer.Suffix(missing));
        Assert.Throws<FileNotFoundException>(() => new FileInfo(missing).SuffixName());
        Assert.Throws<FileNotFoundException>(() => Sizer.AllSuffix([missing]));
    }

    [Fact]
    public void DirectoryPathThrows() {
        Assert.Throws<FileNotFoundException>(() => Sizer.Suffix(root.FullName));
    }

    [Fact]
    public void BadDecimalPlacesThrowForFiles() {
        string path = CreateFile("a.bin", 1024);
        Assert.Throws<ArgumentOutOfRangeException>("decimalPlaces", () => Sizer.Suffix(path, 29));
        Assert.Throws<ArgumentOutOfRangeException>("decimalPlaces", () => Sizer.TrySuffix(path, out _, -1));
    }

    [Fact]
    public void TrySuffixReportsMissingFilesWithoutThrowing() {
        string path = CreateFile("a.bin", 2048);
        string missing = Path.Combine(root.FullName, "nowhere", "missing.bin");

        Assert.True(Sizer.TrySuffix(path, out string size, provider: Invariant));
        Assert.Equal("2 KB", size);
        Assert.True(Sizer.TrySuffixName(path, out string name, provider: Invariant));
        Assert.Equal("2 Kilobytes", name);

        Assert.False(Sizer.TrySuffix(missing, out string empty));
        Assert.Equal(string.Empty, empty);
        Assert.False(Sizer.TrySuffixName(root.FullName, out _));
    }

    [Fact]
    public void DirectorySizeIncludesSubfoldersByDefault() {
        CreateFile("a.bin", 1024);
        root.CreateSubdirectory("sub").CreateSubdirectory("deeper");
        CreateFile(Path.Combine("sub", "b.bin"), 1024);
        CreateFile(Path.Combine("sub", "deeper", "c.bin"), 1024);

        Assert.Equal("3 KB", root.Suffix(provider: Invariant));
        Assert.Equal("3 Kilobytes", root.SuffixName(provider: Invariant));
        Assert.Equal("1 KB", root.Suffix(provider: Invariant, recursive: false));
        Assert.Equal("1 Kilobyte", root.SuffixName(provider: Invariant, recursive: false));
    }

    [Fact]
    public void EmptyDirectoryIsZeroBytes() {
        Assert.Equal("0 bytes", root.Suffix(provider: Invariant));
    }

    [Fact]
    public void MissingDirectoryThrows() {
        DirectoryInfo missing = new(Path.Combine(root.FullName, "missing"));
        Assert.Throws<DirectoryNotFoundException>(() => missing.Suffix());
    }

    private string CreateFile(string name, int length) {
        string path = Path.Combine(root.FullName, name);
        File.WriteAllBytes(path, new byte[length]);
        return path;
    }
}