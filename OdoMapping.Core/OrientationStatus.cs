namespace OdoMapping.Core;

/// <summary>
/// Conditions reported with an <see cref="OrientationSample"/>.  A flags enum, because several
/// can hold at once.  Only <see cref="NotInitialized"/> makes the orientation unusable; the rest
/// describe how much to trust it.
/// </summary>
[Flags]
public enum OrientationStatus
{
    /// <summary>Normal operation.</summary>
    Valid = 0,
    
    /// <summary>
    /// The filter has not been initialized. <see cref="OrientationSample.Orientation"/> is
    /// <see cref="QuaternionDouble.Invalid"/>.
    /// </summary>
    NotInitialized = 1 << 0,
    
    /// <summary>
    /// The accelerometer was rejected (its magnitude was too far from 1 g), so this update
    /// integrated the gyroscope only and did not correct tilt.
    /// </summary>
    AccelRejected = 1 << 1,
    
    /// <summary>No magnetometer data; yaw is unobserved and drifting. Expected in many setups.</summary>
    NoMagnetometer = 1 << 2,
    
    /// <summary>The virtual sensor is running with at least one sensor marked failed.</summary>
    DegradedSensor = 1 << 3,
    
    /// <summary>The input samples' timestamps disagreed, so the update was not applied.</summary>
    TimestampMismatch = 1 << 4,
    
    /// <summary>A gyroscope or accelerometer value was not finite, so the update was not applied.</summary>
    InvalidInput = 1 << 5,
}
