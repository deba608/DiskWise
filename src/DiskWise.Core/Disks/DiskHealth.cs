namespace DiskWise.Core.Disks;

public enum DiskHealth
{
    Unknown,
    Healthy,
    Warning,
    Unhealthy,
}

/// <summary>Plain wording for the health Windows reports. DiskWise runs no check of its own.</summary>
public static class DiskHealthText
{
    // Codes from the HealthStatus property of MSFT_Disk.
    public static DiskHealth From(long? code) => code switch
    {
        0 => DiskHealth.Healthy,
        1 => DiskHealth.Warning,
        2 => DiskHealth.Unhealthy,
        _ => DiskHealth.Unknown,
    };

    public static string Explain(DiskHealth health) => health switch
    {
        DiskHealth.Healthy => "Health: Windows reports no problems.",
        DiskHealth.Warning => "Health: Windows reports a warning for this disk. Back up your files.",
        DiskHealth.Unhealthy => "Health: Windows reports a problem with this disk. Back up your files now.",
        _ => "Health: not available.",
    };
}
