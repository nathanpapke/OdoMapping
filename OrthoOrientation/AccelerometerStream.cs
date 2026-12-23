using OdoMapping.Core;
using OdoMapping.Core.Numerics;

namespace OrthoOrientation;

/// <summary>
/// Specific force from one accelerometer, in m/s^2.  Includes gravity: about +9.81 on Z when level and at rest.
/// </summary>
public sealed class AccelerometerStream : VectorSensorStream
{
    /// <summary>
    /// Standard gravity, in m/s^2.
    /// </summary>
    public const double StandardGravity = 9.80665;
    
    private Vector3Double _bias = Vector3Double.Zero;
    private Vector3Double _scale = Vector3Double.One;
    
    /// <inheritdoc cref="VectorSensorStream.VectorSensorStream(SensorMount, string, int)"/>
    public AccelerometerStream(
        SensorMount mount, string outputFrameId = "base_link", int capacity = DefaultCapacity)
        : base(mount, outputFrameId, capacity)
    {
    }
    
    /// <summary>
    /// Sets the calibration, <c>(raw − bias) * scale</c>, for samples pushed from now on.
    /// Returns <c>false</c>, changing nothing, if a value is not finite.
    /// </summary>
    public bool SetCalibration(Vector3Double bias, Vector3Double scale)
    {
        if (!bias.IsFinite || !scale.IsFinite)
        {
            return false;
        }
        
        lock (SyncRoot)
        {
            _bias = bias;
            _scale = scale;
        }
        
        return true;
    }
    
    /// <summary>
    /// How far a reading's magnitude is from 1 g, in g.  Zero at rest.
    /// </summary>
    public static double MagnitudeDeviationFromG(Vector3Double acceleration) =>
        Math.Abs(acceleration.Length() / StandardGravity - 1.0);
    
    /// <inheritdoc/>
    protected override Vector3Double Correct(Vector3Double raw) => Scale(raw - _bias, _scale);
}
