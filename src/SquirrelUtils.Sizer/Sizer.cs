using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace SquirrelUtils;

/// <summary>
/// Turns byte counts, files and folders into readable sizes such as "1.5 GB", and back again.
/// </summary>
/// <remarks>
/// Paths are used exactly as given. Nothing restricts them to a particular folder, so validate
/// any path that comes from an untrusted source before passing it in.
/// </remarks>
public static class Sizer {
    private const int MaxDecimalPlaces = 28;

    private static readonly string[] SizeSuffixes = ["bytes", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB"];

    private static readonly string[] SizeNames = ["Byte", "Kilobyte", "Megabyte", "Gigabyte", "Terabyte", "Petabyte", "Exabyte", "Zettabyte", "Yottabyte"];

    private static readonly string[] IecSuffixes = ["bytes", "KiB", "MiB", "GiB", "TiB", "PiB", "EiB", "ZiB", "YiB"];

    private static readonly string[] IecNames = ["Byte", "Kibibyte", "Mebibyte", "Gibibyte", "Tebibyte", "Pebibyte", "Exbibyte", "Zebibyte", "Yobibyte"];

    private static readonly FrozenDictionary<string, (int Index, bool Iec)> UnitLookup = BuildUnitLookup();

    private static readonly EnumerationOptions WalkOptions = new() {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.None
    };

    /// <summary>
    /// Formats a byte count with a short unit, such as "1.5 GB".
    /// </summary>
    /// <param name="value">The number of bytes.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>The formatted size.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative, <paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    public static string Suffix(long value, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(NonNegative(value), decimalPlaces, includeNumber, provider, units, false);
    }

    /// <inheritdoc cref="Suffix(long, int, bool, IFormatProvider?, SizeUnits)"/>
    public static string Suffix(ulong value, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(value, decimalPlaces, includeNumber, provider, units, false);
    }

    /// <summary>
    /// Formats the size of a file with a short unit, such as "1.5 GB".
    /// </summary>
    /// <param name="file">The path of the file. It is used as given and is not restricted to any folder.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>The formatted size.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="file"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    /// <exception cref="FileNotFoundException">The file does not exist, or the path is a directory.</exception>
    public static string Suffix(string file, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(Length(file), decimalPlaces, includeNumber, provider, units, false);
    }

    /// <summary>
    /// Formats the combined size of several files with a short unit, such as "1.5 GB".
    /// </summary>
    /// <param name="files">The paths of the files. They are used as given and are not restricted to any folder.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>The formatted size.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="files"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="files"/> contains a null entry.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    /// <exception cref="FileNotFoundException">One of the files does not exist, or its path is a directory.</exception>
    public static string AllSuffix(IEnumerable<string> files, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(Total(files), decimalPlaces, includeNumber, provider, units, false);
    }

    /// <inheritdoc cref="AllSuffix(IEnumerable{string}, int, bool, IFormatProvider?, SizeUnits)"/>
    public static string AllSuffix(IEnumerable<FileInfo> files, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(Total(files), decimalPlaces, includeNumber, provider, units, false);
    }

    /// <summary>
    /// Formats a byte count with a full unit name, such as "1.5 Gigabytes".
    /// </summary>
    /// <param name="value">The number of bytes.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>The formatted size.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative, <paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    public static string SuffixName(long value, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(NonNegative(value), decimalPlaces, includeNumber, provider, units, true);
    }

    /// <inheritdoc cref="SuffixName(long, int, bool, IFormatProvider?, SizeUnits)"/>
    public static string SuffixName(ulong value, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(value, decimalPlaces, includeNumber, provider, units, true);
    }

    /// <summary>
    /// Formats the size of a file with a full unit name, such as "1.5 Gigabytes".
    /// </summary>
    /// <param name="file">The path of the file. It is used as given and is not restricted to any folder.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>The formatted size.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="file"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    /// <exception cref="FileNotFoundException">The file does not exist, or the path is a directory.</exception>
    public static string SuffixName(string file, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(Length(file), decimalPlaces, includeNumber, provider, units, true);
    }

    /// <summary>
    /// Formats the combined size of several files with a full unit name, such as "1.5 Gigabytes".
    /// </summary>
    /// <param name="files">The paths of the files. They are used as given and are not restricted to any folder.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>The formatted size.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="files"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="files"/> contains a null entry.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    /// <exception cref="FileNotFoundException">One of the files does not exist, or its path is a directory.</exception>
    public static string AllSuffixName(IEnumerable<string> files, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(Total(files), decimalPlaces, includeNumber, provider, units, true);
    }

    /// <inheritdoc cref="AllSuffixName(IEnumerable{string}, int, bool, IFormatProvider?, SizeUnits)"/>
    public static string AllSuffixName(IEnumerable<FileInfo> files, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return Format(Total(files), decimalPlaces, includeNumber, provider, units, true);
    }

    /// <param name="file">The file to measure.</param>
    extension(FileInfo file) {
        /// <summary>
        /// Formats the size of the file with a short unit, such as "1.5 GB".
        /// </summary>
        /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
        /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
        /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
        /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
        /// <returns>The formatted size.</returns>
        /// <exception cref="ArgumentNullException">The file is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        public string Suffix(int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
            return Format(Length(file), decimalPlaces, includeNumber, provider, units, false);
        }

        /// <summary>
        /// Formats the size of the file with a full unit name, such as "1.5 Gigabytes".
        /// </summary>
        /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
        /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
        /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
        /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
        /// <returns>The formatted size.</returns>
        /// <exception cref="ArgumentNullException">The file is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        public string SuffixName(int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
            return Format(Length(file), decimalPlaces, includeNumber, provider, units, true);
        }
    }

    /// <param name="directory">The folder to total.</param>
    extension(DirectoryInfo directory) {
        /// <summary>
        /// Formats the total size of the files in the folder with a short unit, such as "1.5 GB".
        /// </summary>
        /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
        /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
        /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
        /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
        /// <param name="recursive">Whether to include subfolders. Default is true.</param>
        /// <returns>The formatted size.</returns>
        /// <remarks>
        /// Files and subfolders that cannot be read are skipped. Symbolic links and junctions to folders are not followed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The folder is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        public string Suffix(int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary, bool recursive = true) {
            return Format(Total(directory, recursive), decimalPlaces, includeNumber, provider, units, false);
        }

        /// <summary>
        /// Formats the total size of the files in the folder with a full unit name, such as "1.5 Gigabytes".
        /// </summary>
        /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
        /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
        /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
        /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
        /// <param name="recursive">Whether to include subfolders. Default is true.</param>
        /// <returns>The formatted size.</returns>
        /// <remarks>
        /// Files and subfolders that cannot be read are skipped. Symbolic links and junctions to folders are not followed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The folder is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        public string SuffixName(int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary, bool recursive = true) {
            return Format(Total(directory, recursive), decimalPlaces, includeNumber, provider, units, true);
        }
    }

    /// <summary>
    /// Formats the size of a file with a short unit, without throwing when the file is missing.
    /// </summary>
    /// <param name="file">The path of the file. It is used as given and is not restricted to any folder.</param>
    /// <param name="result">The formatted size, or an empty string when the file does not exist.</param>
    /// <param name="decimalPlaces">How many decimal places to show, from 0 to 28. Default is 0.</param>
    /// <param name="includeNumber">Whether to include the number in the result. Default is true.</param>
    /// <param name="provider">Culture used to format the number. Default is the current culture.</param>
    /// <param name="units">The unit convention. Default is <see cref="SizeUnits.Binary"/>.</param>
    /// <returns>True when the file exists; otherwise false.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="file"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimalPlaces"/> is less than 0 or greater than 28, or <paramref name="units"/> is not a defined value.</exception>
    public static bool TrySuffix(string file, out string result, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return TryFormat(file, out result, decimalPlaces, includeNumber, provider, units, false);
    }

    /// <summary>
    /// Formats the size of a file with a full unit name, without throwing when the file is missing.
    /// </summary>
    /// <inheritdoc cref="TrySuffix(string, out string, int, bool, IFormatProvider?, SizeUnits)"/>
    public static bool TrySuffixName(string file, out string result, int decimalPlaces = 0, bool includeNumber = true, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        return TryFormat(file, out result, decimalPlaces, includeNumber, provider, units, true);
    }

    /// <summary>
    /// Converts text such as "1.5 GB", "10MB" or "3 Kilobytes" to a number of bytes.
    /// </summary>
    /// <param name="text">The text to convert. Unit names are matched without regard to case; a number with no unit is read as bytes.</param>
    /// <param name="provider">Culture used to read the number. Default is the current culture.</param>
    /// <param name="units">How to read KB, MB and the other non-IEC units: 1000-based for <see cref="SizeUnits.Decimal"/>, otherwise 1024-based. KiB, MiB and the other IEC units are always 1024-based.</param>
    /// <returns>The number of bytes, rounded to the nearest whole byte.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="units"/> is not a defined value.</exception>
    /// <exception cref="FormatException"><paramref name="text"/> is not a size, or is negative.</exception>
    /// <exception cref="OverflowException">The size does not fit in a <see cref="long"/>.</exception>
    public static long Parse(string text, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        ArgumentNullException.ThrowIfNull(text);
        return Parse(text.AsSpan(), provider, units);
    }

    /// <inheritdoc cref="Parse(string, IFormatProvider?, SizeUnits)"/>
    public static long Parse(ReadOnlySpan<char> text, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        CheckUnits(units);
        if (TryParseCore(text, provider, units, out long bytes, out bool overflow)) {
            return bytes;
        }

        throw overflow
            ? new OverflowException($"'{text}' is too large to fit in a 64-bit byte count.")
            : new FormatException($"'{text}' is not a valid size.");
    }

    /// <summary>
    /// Converts text such as "1.5 GB", "10MB" or "3 Kilobytes" to a number of bytes, without throwing when the text is not a size.
    /// </summary>
    /// <param name="text">The text to convert. Unit names are matched without regard to case; a number with no unit is read as bytes.</param>
    /// <param name="bytes">The number of bytes, rounded to the nearest whole byte, or 0 when the conversion fails.</param>
    /// <param name="provider">Culture used to read the number. Default is the current culture.</param>
    /// <param name="units">How to read KB, MB and the other non-IEC units: 1000-based for <see cref="SizeUnits.Decimal"/>, otherwise 1024-based. KiB, MiB and the other IEC units are always 1024-based.</param>
    /// <returns>True when the text was converted; false when it is null, not a size, negative, or too large.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="units"/> is not a defined value.</exception>
    public static bool TryParse(string? text, out long bytes, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        CheckUnits(units);
        if (text is null) {
            bytes = 0;
            return false;
        }

        return TryParseCore(text, provider, units, out bytes, out _);
    }

    /// <inheritdoc cref="TryParse(string?, out long, IFormatProvider?, SizeUnits)"/>
    public static bool TryParse(ReadOnlySpan<char> text, out long bytes, IFormatProvider? provider = null, SizeUnits units = SizeUnits.Binary) {
        CheckUnits(units);
        return TryParseCore(text, provider, units, out bytes, out _);
    }

    private static string Format(ulong bytes, int decimalPlaces, bool includeNumber, IFormatProvider? provider, SizeUnits units, bool longNames) {
        CheckDecimalPlaces(decimalPlaces);
        CheckUnits(units);
        (decimal number, int index) = Scale(bytes, decimalPlaces, units);
        return includeNumber
            ? $"{number.ToString("F" + decimalPlaces, provider)} {UnitName(index, units, longNames, number != 1)}"
            : UnitName(index, units, longNames, true);
    }

    private static bool TryFormat(string file, out string result, int decimalPlaces, bool includeNumber, IFormatProvider? provider, SizeUnits units, bool longNames) {
        ArgumentNullException.ThrowIfNull(file);
        CheckDecimalPlaces(decimalPlaces);
        CheckUnits(units);
        try {
            result = Format(Length(file), decimalPlaces, includeNumber, provider, units, longNames);
            return true;
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException) {
            result = string.Empty;
            return false;
        }
    }

    private static (decimal Number, int Index) Scale(ulong value, int decimalPlaces, SizeUnits units) {
        decimal divisor = Divisor(units);
        int index = 0;
        decimal number = value;
        decimal rounded = decimal.Round(number, decimalPlaces, MidpointRounding.AwayFromZero);
        while (rounded >= 1000) {
            number /= divisor;
            index++;
            rounded = decimal.Round(number, decimalPlaces, MidpointRounding.AwayFromZero);
        }

        return (rounded, index);
    }

    private static decimal Divisor(SizeUnits units) {
        return (units == SizeUnits.Decimal) ? 1000 : 1024;
    }

    private static string UnitName(int index, SizeUnits units, bool longNames, bool plural) {
        bool iec = units == SizeUnits.BinaryIec;
        return (longNames, plural) switch {
            (true, true) => (iec ? IecNames[index] : SizeNames[index]) + "s",
            (true, false) => iec ? IecNames[index] : SizeNames[index],
            (false, false) when index == 0 => "byte",
            _ => iec ? IecSuffixes[index] : SizeSuffixes[index]
        };
    }

    private static void CheckDecimalPlaces(int decimalPlaces) {
        ArgumentOutOfRangeException.ThrowIfNegative(decimalPlaces);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decimalPlaces, MaxDecimalPlaces);
    }

    private static void CheckUnits(SizeUnits units) {
        if (!Enum.IsDefined(units)) {
            throw new ArgumentOutOfRangeException(nameof(units), units, "Unknown unit convention.");
        }
    }

    private static ulong NonNegative(long value) {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return (ulong)value;
    }

    private static ulong Length(string file) {
        ArgumentNullException.ThrowIfNull(file);
        return (ulong)new FileInfo(file).Length;
    }

    private static ulong Length(FileInfo file) {
        ArgumentNullException.ThrowIfNull(file);
        return (ulong)file.Length;
    }

    private static ulong Total(IEnumerable<string> files) {
        ArgumentNullException.ThrowIfNull(files);
        ulong total = 0;
        foreach (string file in files) {
            if (file is null) {
                throw new ArgumentException("The list of files contains a null entry.", nameof(files));
            }

            total = checked(total + Length(file));
        }

        return total;
    }

    private static ulong Total(IEnumerable<FileInfo> files) {
        ArgumentNullException.ThrowIfNull(files);
        ulong total = 0;
        foreach (FileInfo file in files) {
            if (file is null) {
                throw new ArgumentException("The list of files contains a null entry.", nameof(files));
            }

            total = checked(total + Length(file));
        }

        return total;
    }

    private static ulong Total(DirectoryInfo directory, bool recursive) {
        ArgumentNullException.ThrowIfNull(directory);
        directory.Refresh();
        if (!directory.Exists) {
            throw new DirectoryNotFoundException($"Could not find directory '{directory.FullName}'.");
        }

        ulong total = 0;
        Stack<DirectoryInfo> pending = new();
        pending.Push(directory);
        while (pending.TryPop(out DirectoryInfo? current)) {
            try {
                foreach (FileSystemInfo entry in current.EnumerateFileSystemInfos("*", WalkOptions)) {
                    if (entry is FileInfo file) {
                        total = checked(total + (ulong)file.Length);
                    }
                    else if (recursive && (entry is DirectoryInfo { LinkTarget: null } child)) {
                        pending.Push(child);
                    }
                }
            }
            catch (DirectoryNotFoundException) {
                // Skip folders deleted while the walk was in progress.
            }
        }

        return total;
    }

    private static bool TryParseCore(ReadOnlySpan<char> text, IFormatProvider? provider, SizeUnits units, out long bytes, out bool overflow) {
        bytes = 0;
        overflow = false;
        ReadOnlySpan<char> trimmed = text.Trim();
        int split = trimmed.Length;
        while ((split > 0) && char.IsLetter(trimmed[split - 1])) {
            split--;
        }

        ReadOnlySpan<char> numberText = trimmed[..split];
        ReadOnlySpan<char> unitText = trimmed[split..];
        if (!decimal.TryParse(numberText, NumberStyles.Number, provider, out decimal number) || decimal.IsNegative(number)) {
            return false;
        }

        (int Index, bool Iec) unit = (0, false);
        if (!unitText.IsEmpty && !UnitLookup.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(unitText, out unit)) {
            return false;
        }

        decimal divisor = unit.Iec ? 1024 : Divisor(units);
        try {
            decimal total = number;
            for (int i = 0; i < unit.Index; i++) {
                total *= divisor;
            }

            total = decimal.Round(total, 0, MidpointRounding.AwayFromZero);
            if (total > long.MaxValue) {
                overflow = true;
                return false;
            }

            bytes = (long)total;
            return true;
        }
        catch (OverflowException) {
            overflow = true;
            return false;
        }
    }

    private static FrozenDictionary<string, (int Index, bool Iec)> BuildUnitLookup() {
        Dictionary<string, (int Index, bool Iec)> lookup = new(StringComparer.OrdinalIgnoreCase) {
            ["b"] = (0, false)
        };
        for (int i = 0; i < SizeSuffixes.Length; i++) {
            lookup[SizeSuffixes[i]] = (i, false);
            lookup[SizeNames[i]] = (i, false);
            lookup[SizeNames[i] + "s"] = (i, false);
            if (i > 0) {
                lookup[IecSuffixes[i]] = (i, true);
                lookup[IecNames[i]] = (i, true);
                lookup[IecNames[i] + "s"] = (i, true);
            }
        }

        return lookup.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }
}
