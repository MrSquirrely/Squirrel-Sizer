using System;
using System.Globalization;
using System.Threading.Tasks;

using Xunit;

namespace SquirrelUtils.Tests;

public class FormatTests {
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Theory]
    [InlineData(0L, 0, "0 bytes")]
    [InlineData(1L, 0, "1 byte")]
    [InlineData(2L, 0, "2 bytes")]
    [InlineData(999L, 0, "999 bytes")]
    [InlineData(1000L, 0, "1 KB")]
    [InlineData(1023L, 0, "1 KB")]
    [InlineData(1024L, 0, "1 KB")]
    [InlineData(1048575L, 0, "1 MB")]
    [InlineData(1048576L, 0, "1 MB")]
    [InlineData(1234500L, 0, "1 MB")]
    [InlineData(1234500L, 2, "1.18 MB")]
    [InlineData(1234500L, 4, "1.1773 MB")]
    [InlineData(3221225472L, 0, "3 GB")]
    [InlineData(long.MaxValue, 0, "8 EB")]
    public void SuffixFormatsBoundaries(long value, int decimalPlaces, string expected) {
        Assert.Equal(expected, Sizer.Suffix(value, decimalPlaces, provider: Invariant));
    }

    [Fact]
    public void SuffixHandlesLargestUnsignedValue() {
        Assert.Equal("16 EB", Sizer.Suffix(ulong.MaxValue, provider: Invariant));
        Assert.Equal("16 Exabytes", Sizer.SuffixName(ulong.MaxValue, provider: Invariant));
    }

    [Theory]
    [InlineData(1572864L, 2, "1.50 MB")]
    [InlineData(1048576L, 2, "1.00 MB")]
    [InlineData(2560L, 0, "3 KB")]
    [InlineData(1536L, 0, "2 KB")]
    public void SuffixUsesFixedDecimalsAndRoundsAwayFromZero(long value, int decimalPlaces, string expected) {
        Assert.Equal(expected, Sizer.Suffix(value, decimalPlaces, provider: Invariant));
    }

    [Theory]
    [InlineData(1023591L, 0, "1 MB")]
    [InlineData(1023591L, 1, "999.6 KB")]
    [InlineData(1023591L, 2, "999.60 KB")]
    public void SuffixNeverPrintsAThousandOrMore(long value, int decimalPlaces, string expected) {
        Assert.Equal(expected, Sizer.Suffix(value, decimalPlaces, provider: Invariant));
    }

    [Theory]
    [InlineData(0L, 0, "0 Bytes")]
    [InlineData(1L, 0, "1 Byte")]
    [InlineData(2L, 0, "2 Bytes")]
    [InlineData(1024L, 0, "1 Kilobyte")]
    [InlineData(2048L, 0, "2 Kilobytes")]
    [InlineData(1234500L, 0, "1 Megabyte")]
    [InlineData(1234500L, 4, "1.1773 Megabytes")]
    [InlineData(1048576L, 2, "1.00 Megabyte")]
    public void SuffixNameUsesSingularOnlyForOne(long value, int decimalPlaces, string expected) {
        Assert.Equal(expected, Sizer.SuffixName(value, decimalPlaces, provider: Invariant));
    }

    [Fact]
    public void IncludeNumberFalseReturnsOnlyTheUnit() {
        Assert.Equal("MB", Sizer.Suffix(1234500L, includeNumber: false));
        Assert.Equal("Megabytes", Sizer.SuffixName(1234500L, includeNumber: false));
        Assert.Equal("bytes", Sizer.Suffix(1L, includeNumber: false));
        Assert.Equal("Bytes", Sizer.SuffixName(1L, includeNumber: false));
        Assert.Equal("MiB", Sizer.Suffix(1234500L, includeNumber: false, units: SizeUnits.BinaryIec));
        Assert.Equal("Mebibytes", Sizer.SuffixName(1234500L, includeNumber: false, units: SizeUnits.BinaryIec));
    }

    [Theory]
    [InlineData(SizeUnits.Binary, "1.18 MB", "1.18 Megabytes")]
    [InlineData(SizeUnits.BinaryIec, "1.18 MiB", "1.18 Mebibytes")]
    [InlineData(SizeUnits.Decimal, "1.23 MB", "1.23 Megabytes")]
    public void UnitConventionIsHonoured(SizeUnits units, string expectedShort, string expectedLong) {
        Assert.Equal(expectedShort, Sizer.Suffix(1234500L, 2, provider: Invariant, units: units));
        Assert.Equal(expectedLong, Sizer.SuffixName(1234500L, 2, provider: Invariant, units: units));
    }

    [Theory]
    [InlineData(999L, "999 bytes")]
    [InlineData(1000L, "1 KB")]
    [InlineData(999999L, "1 MB")]
    [InlineData(1000000L, "1 MB")]
    public void DecimalUnitsDivideByOneThousand(long value, string expected) {
        Assert.Equal(expected, Sizer.Suffix(value, provider: Invariant, units: SizeUnits.Decimal));
    }

    [Fact]
    public void GivenCultureIsUsed() {
        Assert.Equal("1,18 MB", Sizer.Suffix(1234500L, 2, provider: CultureInfo.GetCultureInfo("de-DE")));
        Assert.Equal("1.18 MB", Sizer.Suffix(1234500L, 2, provider: Invariant));
    }

    [Fact]
    public void CurrentCultureIsTheDefault() {
        CultureInfo original = CultureInfo.CurrentCulture;
        try {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("1,18 MB", Sizer.Suffix(1234500L, 2));
            Assert.Equal("1,18 Megabytes", Sizer.SuffixName(1234500L, 2));
        }
        finally {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void NegativeValuesThrow(long value) {
        Assert.Throws<ArgumentOutOfRangeException>("value", () => Sizer.Suffix(value));
        Assert.Throws<ArgumentOutOfRangeException>("value", () => Sizer.SuffixName(value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(29)]
    public void BadDecimalPlacesThrow(int decimalPlaces) {
        Assert.Throws<ArgumentOutOfRangeException>("decimalPlaces", () => Sizer.Suffix(1024L, decimalPlaces));
        Assert.Throws<ArgumentOutOfRangeException>("decimalPlaces", () => Sizer.SuffixName(1024UL, decimalPlaces));
    }

    [Fact]
    public void MaximumDecimalPlacesWork() {
        Assert.Equal("1." + new string('0', 28) + " KB", Sizer.Suffix(1024L, 28, provider: Invariant));
    }

    [Fact]
    public void UndefinedUnitsThrow() {
        Assert.Throws<ArgumentOutOfRangeException>("units", () => Sizer.Suffix(1024L, units: (SizeUnits)99));
    }

    [Fact]
    public void LongAndUnsignedLongVariablesBothCompileAndAgree() {
        long signed = 1234500;
        ulong unsigned = 1234500;
        Assert.Equal(Sizer.Suffix(signed), Sizer.Suffix(unsigned));
        Assert.Equal(Sizer.SuffixName(signed), Sizer.SuffixName(unsigned));
        Assert.Equal("1 KB", Sizer.Suffix(1024));
    }

    [Fact]
    public void ConcurrentCallsDoNotMixUnits() {
        Parallel.For(0, 200_000, static i => {
            bool small = (i % 2) == 0;
            string result = Sizer.Suffix(small ? 2048L : 1610612736L, 1, provider: CultureInfo.InvariantCulture);
            Assert.Equal(small ? "2.0 KB" : "1.5 GB", result);
        });
    }
}