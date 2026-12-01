using System;
using System.Globalization;

using Xunit;

namespace SquirrelUtils.Tests;

public class ParseTests {
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Theory]
    [InlineData("1.5 GB", 1610612736L)]
    [InlineData("10MB", 10485760L)]
    [InlineData("3 Kilobytes", 3072L)]
    [InlineData("1 kilobyte", 1024L)]
    [InlineData("512", 512L)]
    [InlineData("512 b", 512L)]
    [InlineData("1 byte", 1L)]
    [InlineData("2 Bytes", 2L)]
    [InlineData("1 KiB", 1024L)]
    [InlineData("1 mib", 1048576L)]
    [InlineData("2 Mebibytes", 2097152L)]
    [InlineData("  1 kb  ", 1024L)]
    [InlineData("0 GB", 0L)]
    [InlineData("1,024 KB", 1048576L)]
    [InlineData("0.5 KB", 512L)]
    [InlineData("7 EB", 8070450532247928832L)]
    public void ParseReadsSizes(string text, long expected) {
        Assert.Equal(expected, Sizer.Parse(text, Invariant));
        Assert.True(Sizer.TryParse(text, out long bytes, Invariant));
        Assert.Equal(expected, bytes);
    }

    [Theory]
    [InlineData("1 MB", 1000000L)]
    [InlineData("1 Megabyte", 1000000L)]
    [InlineData("1 MiB", 1048576L)]
    [InlineData("1 Mebibyte", 1048576L)]
    public void DecimalUnitsOnlyAffectNonIecNames(string text, long expected) {
        Assert.Equal(expected, Sizer.Parse(text, Invariant, SizeUnits.Decimal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("GB")]
    [InlineData("-1 KB")]
    [InlineData("1 XB")]
    [InlineData("1.5.2 MB")]
    [InlineData("1 MB extra")]
    public void InvalidTextIsRejected(string text) {
        Assert.Throws<FormatException>(() => Sizer.Parse(text, Invariant));
        Assert.False(Sizer.TryParse(text, out long bytes, Invariant));
        Assert.Equal(0L, bytes);
    }

    [Theory]
    [InlineData("9 EB")]
    [InlineData("99999999999999999999999 YB")]
    public void TooLargeIsRejected(string text) {
        Assert.Throws<OverflowException>(() => Sizer.Parse(text, Invariant));
        Assert.False(Sizer.TryParse(text, out _, Invariant));
    }

    [Fact]
    public void NullTextIsHandled() {
        Assert.Throws<ArgumentNullException>("text", () => Sizer.Parse(null!));
        Assert.False(Sizer.TryParse(null, out _));
    }

    [Fact]
    public void SpansAreParsedWithoutAllocatingASubstring() {
        ReadOnlySpan<char> line = "size=1.5 GB;";
        ReadOnlySpan<char> slice = line[5..^1];
        Assert.Equal(1610612736L, Sizer.Parse(slice, Invariant));
        Assert.True(Sizer.TryParse(slice, out long bytes, Invariant));
        Assert.Equal(1610612736L, bytes);
        Assert.False(Sizer.TryParse(line, out _, Invariant));
        Assert.False(Sizer.TryParse(ReadOnlySpan<char>.Empty, out _, Invariant));
    }

    [Fact]
    public void UndefinedUnitsThrow() {
        Assert.Throws<ArgumentOutOfRangeException>("units", () => Sizer.Parse("1 KB", units: (SizeUnits)99));
        Assert.Throws<ArgumentOutOfRangeException>("units", () => Sizer.TryParse("1 KB", out _, units: (SizeUnits)99));
    }

    [Fact]
    public void GivenCultureIsUsed() {
        Assert.Equal(1610612736L, Sizer.Parse("1,5 GB", CultureInfo.GetCultureInfo("de-DE")));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(999L)]
    [InlineData(1000L)]
    [InlineData(123456L)]
    [InlineData(1234500L)]
    [InlineData(98765432100L)]
    [InlineData(long.MaxValue / 2)]
    public void ParseReversesSuffixWithinRounding(long value) {
        foreach (SizeUnits units in Enum.GetValues<SizeUnits>()) {
            long fromShort = Sizer.Parse(Sizer.Suffix(value, 2, provider: Invariant, units: units), Invariant, units);
            long fromLong = Sizer.Parse(Sizer.SuffixName(value, 2, provider: Invariant, units: units), Invariant, units);
            long tolerance = value / 100;
            Assert.InRange(fromShort, value - tolerance, value + tolerance);
            Assert.InRange(fromLong, value - tolerance, value + tolerance);
        }
    }
}