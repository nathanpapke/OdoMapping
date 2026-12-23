using OdoMapping.Core.Numerics;

namespace OdoMapping.Core;

public readonly record struct OrientationSample(
    Timestamp Stamp,
    string FrameId,
    QuaternionDouble Orientation,
    Vector3Double AngularVelocity,
    Vector3Double LinearAcceleration,
    double CorrectionMagnitude,
    OrientationStatus Status)
{
    /// <summary>
    /// True when <see cref="Orientation"/> is usable: the filter is initialized and the
    /// orientation is a valid rotation.  The other status flags describe trust, not validity.
    /// </summary>
    public bool IsValid =>
        (Status & OrientationStatus.NotInitialized) == 0 && Orientation.IsValidRotation;
}
