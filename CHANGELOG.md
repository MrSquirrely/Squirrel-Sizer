# Changelog

## 3.0.0

### Migrating from 2.x

| 2.x | 3.0 |
| --- | --- |
| `using SquirrelUtils.Sizer;` | `using SquirrelUtils;` |
| `GetSizeSuffix(value)` / `GetSizeSuffix(file)` | `Suffix(value)` / `Suffix(file)` |
| `GetFullSizeSuffix(files)` | `AllSuffix(files)` |
| `GetSizeName(value)` / `GetSizeName(file)` | `SuffixName(value)` / `SuffixName(file)` |
| `GetFullSizeName(files)` | `AllSuffixName(files)` |
| `fileInfo.Suffix()` returned only the unit (`"KB"`) | Returns number and unit (`"12 KB"`). Pass `includeNumber: false` for the old result. |
| `AllSuffix(List<string>)` | `AllSuffix(IEnumerable<string>)`. Existing calls compile unchanged. |

The call sites themselves (`Sizer.Suffix(...)`) are unchanged. Recompile against 3.0; it is not a drop-in binary replacement.

### Output changes

- `decimalPlaces` now always gives that many decimals: `1.50 MB`, not `1.5 MB`.
- Halves round away from zero: 2.5 KB at 0 decimals is `3 KB`, not `2 KB`.
- A value just under the next unit no longer prints as `1000 KB`; it rolls over to `1 MB`.
- Long names are singular for exactly 1 and capitalised throughout: `1 Byte`, `500 Bytes`, `1 Megabyte`, `2 Megabytes`.
- `Suffix(1)` is `1 byte` rather than `1 bytes`.

### Fixed

- Totals above 2 GB in `AllSuffix` / `AllSuffixName` were wrong (#1).
- The library was not thread-safe (#2).
- Negative values printed as `16 EB`; they now throw `ArgumentOutOfRangeException` (#3).
- README examples did not compile or showed the wrong output (#4).
- `includeNumber` defaulted to `false` on the `FileInfo` extension methods only (#5).
- Arguments are validated and exceptions documented (#11).
- `icon.ico` is no longer added to consuming projects (#14).
- Package metadata points to the current repository (#15).

### Added

- `provider` parameter to choose the culture (#6).
- `units` parameter and `SizeUnits` enum: `Binary`, `BinaryIec`, `Decimal` (#10).
- `long` and `ulong` overloads of both `Suffix` and `SuffixName` (#4).
- `AllSuffix` / `AllSuffixName` overloads for `IEnumerable<FileInfo>` (#19).
- `DirectoryInfo` extension methods for folder size (#20).
- `Parse` / `TryParse` to convert text back to bytes, from a `string` or a `ReadOnlySpan<char>` (#21).
- `TrySuffix` / `TrySuffixName` for files that may not exist (#11).
- XML documentation, SourceLink and a symbols package (#17).

### Changed

- Targets `net10.0` instead of `net6.0` (#16).
- Namespace is `SquirrelUtils`, so the class no longer shares its name with the namespace (#12).
- Obsolete `Get*` methods removed (#23).
