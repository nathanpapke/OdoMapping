using OdoMapping.Core;
using OdoMapping.Core.Numerics;

namespace OrthoOrientation;

/// <summary>
/// Angular rate from one gyroscope, in rad/s.
/// </summary>
public sealed class GyroscopeStream : VectorSensorStream
{
    private const int MinStationarySamples = 100;
    
    private Vector3Double _bias = Vector3Double.Zero;
    private Vector3Double _scale = Vector3Double.One;
    
    // Running mean and sum of squared deviations (Welford's method), so no samples are kept.
    private bool _measuring;
    private long _count;
    private Vector3Double _mean;
    private Vector3Double _squares;
    
    /// <inheritdoc cref="VectorSensorStream.VectorSensorStream(SensorMount, string, int)"/>
    public GyroscopeStream(
        SensorMount mount, string outputFrameId = "base_link", int capacity = DefaultCapacity)
        : base(mount, outputFrameId, capacity)
    {
    }
    
    /// <summary>
    /// The largest per-axis standard deviation (rad/s) that still counts as stationary.  An
    /// untuned starting point; set it a few times above the sensor's noise.
    /// </summary>
    public double MaxStationaryDeviation { get; set; } = 0.02;
    
    /// <summary>
    /// The bias in use: sensor frame, rad/s.
    /// </summary>
    public Vector3Double Bias
    {
        get { lock (SyncRoot) { return _bias; } }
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
    /// Starts measuring the bias.  Keep the robot still until <see cref="EndStationaryBias"/>.
    /// </summary>
    public void BeginStationaryBias()
    {
        lock (SyncRoot)
        {
            _measuring = true;
            _count = 0;
            _mean = Vector3Double.Zero;
            _squares = Vector3Double.Zero;
        }
    }
    
    /// <summary>
    /// Stops measuring and uses the mean reading as the bias.  Returns <c>false</c>, keeping the
    /// old bias, if there were fewer than 100 samples or the readings varied too much for the
    /// sensor to have been still.  Rotation at a perfectly steady rate is not detected.
    /// </summary>
    public bool EndStationaryBias()
    {
        lock (SyncRoot)
        {
            bool enough = _measuring && _count >= MinStationarySamples;
            _measuring = false;
            if (!enough)
            {
                return false;
            }

            double variance =
                Math.Max(_squares.X, Math.Max(_squares.Y, _squares.Z)) / (_count - 1);
            if (!(Math.Sqrt(variance) <= MaxStationaryDeviation))
            {
                return false;
            }

            _bias = _mean;
            return true;
        }
    }
    
    /// <inheritdoc/>
    protected override Vector3Double Correct(Vector3Double raw) => Scale(raw - _bias, _scale);
    
    /// <inheritdoc/>
    protected override void OnSampleAccepted(Vector3Double raw)
    {
        if (_measuring)
        {
            _count++;
            Vector3Double fromOldMean = raw - _mean;
            _mean += fromOldMean / _count;
            _squares += Scale(fromOldMean, raw - _mean);
        }
    }
}
