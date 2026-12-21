namespace WiseClothes.Domain;

/// <summary>Lifecycle states of an asynchronous closet scan.</summary>
public enum ScanStatus
{
    /// <summary>Queued, waiting for the scan processor.</summary>
    Pending,

    /// <summary>Currently being tagged by the processor.</summary>
    Processing,

    /// <summary>Successfully tagged; the scan counts toward the monthly meter.</summary>
    Tagged,

    /// <summary>Rejected (blurry/too small/corrupt); a retake is needed and it is free.</summary>
    NeedsRetake,

    /// <summary>Processing failed unexpectedly; a retry is needed.</summary>
    Failed,
}
