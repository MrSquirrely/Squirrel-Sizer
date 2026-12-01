namespace SquirrelUtils;

/// <summary>
/// The convention used to scale a byte count and label the result.
/// </summary>
public enum SizeUnits {
    /// <summary>Divide by 1024, label as KB, MB, GB. The default, and what Windows Explorer does.</summary>
    Binary,

    /// <summary>Divide by 1024, label as KiB, MiB, GiB.</summary>
    BinaryIec,

    /// <summary>Divide by 1000, label as KB, MB, GB. What macOS and drive makers use.</summary>
    Decimal
}
