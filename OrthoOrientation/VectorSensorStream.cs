using OdoMapping.Core;
using OdoMapping.Core.Numerics;

namespace OrthoOrientation;

/// <summary>
/// Recent samples from one sensor, calibrated and rotated into the body frame.  Child classes
/// supply the calibration in <see cref="Correct"/>.
/// </summary>
/// <remarks>Thread-safe: samples may be pushed on one thread and read on another.  Never throws.</remarks>
public abstract class VectorSensorStream
{
    /// <summary>
    /// Default number of samples to keep: two seconds at 1 kHz.
    /// </summary>
    public const int DefaultCapacity = 2048;
    
    private readonly TimedBuffer<VectorSample> _buffer;
    private long _rejectedCount;
    
    /// <param name="mount">
    /// The sensor's mounting. If it is invalid, every sample is rejected; see
    /// <see cref="SensorMount.Status"/>.
    /// </param>
    /// <param name="outputFrameId">The body frame that <paramref name="mount"/> rotates into.</param>
    /// <param name="capacity">How many samples to keep.</param>
    protected VectorSensorStream(SensorMount mount, string outputFrameId, int capacity)
    {
        Mount = mount ?? new SensorMount("", Vector3Double.Zero, QuaternionDouble.Invalid);
        OutputFrameId = outputFrameId ?? "";
        _buffer = new TimedBuffer<VectorSample>(capacity);
    }
    
    /// <summary>
    /// Guards the samples and the calibration.  Already held when <see cref="Correct"/> and
    /// <see cref="OnSampleAccepted"/> are called.
    /// </summary>
    protected object SyncRoot { get; } = new();
    
    /// <summary>
    /// The sensor's mounting relative to the body frame.
    /// </summary>
    public SensorMount Mount { get; }
    
    /// <summary>
    /// The body frame that stored samples are in, normally <c>base_link</c>.
    /// </summary>
    public string OutputFrameId { get; }
    
    /// <summary>
    /// Timestamp of the newest sample, or <c>null</c> if there are none.
    /// </summary>
    public Timestamp? NewestStamp
    {
        get { lock (SyncRoot) { return _buffer.NewestStamp; } }
    }
    
    /// <summary>
    /// How many samples <see cref="Push"/> has rejected.
    /// </summary>
    public long RejectedCount
    {
        get { lock (SyncRoot) { return _rejectedCount; } }
    }
    
    /// <summary>
    /// Adds a raw sample in the sensor's own frame.  Returns <c>false</c> if it was rejected:
    /// the mount is invalid, the frame is not the mount's link, a value is not finite, or the
    /// timestamp is not newer than the last one.
    /// </summary>
    public bool Push(VectorSample raw)
    {
        lock (SyncRoot)
        {
            if (Mount.IsValid && raw.FrameId == Mount.LinkName && raw.Value.IsFinite)
            {
                // Calibrate first, then rotate: bias belongs to the sensor's own axes.
                Vector3Double value = Mount.ToBody(Correct(raw.Value));
                if (value.IsFinite &&
                    _buffer.TryAdd(raw.Stamp, new VectorSample(raw.Stamp, OutputFrameId, value)))
                {
                    OnSampleAccepted(raw.Value);
                    return true;
                }
            }
            
            _rejectedCount++;
            return false;
        }
    }
    
    /// <summary>
    /// Gets the newest sample.  On <c>false</c>, its value is NaN.
    /// </summary>
    public bool TryGetLatest(out VectorSample sample)
    {
        lock (SyncRoot)
        {
            if (_buffer.TryGetLatest(out sample))
            {
                return true;
            }
        }
        
        sample = new VectorSample(default, OutputFrameId, new Vector3Double(double.NaN, double.NaN, double.NaN));
        return false;
    }
    
    /// <summary>
    /// Gets the value at time <paramref name="t"/>, interpolated between the samples on either
    /// side.  Returns <c>false</c>, with a NaN value, if <paramref name="t"/> is outside the
    /// stored range.
    /// </summary>
    public bool TryGetAt(Timestamp t, out VectorSample sample)
    {
        lock (SyncRoot)
        {
            bool found = _buffer.TryGetNeighbors(
                t, out VectorSample before, out VectorSample after, out double fraction);
            Vector3Double value = found
                ? Vector3Double.Lerp(before.Value, after.Value, fraction)
                : new Vector3Double(double.NaN, double.NaN, double.NaN);
            sample = new VectorSample(t, OutputFrameId, value);
            return found;
        }
    }
    
    /// <summary>
    /// Discards the samples but keeps the calibration.  Needed if the clock moves backward, such
    /// as when a recording restarts; otherwise every new sample would be rejected as old.
    /// </summary>
    public void Clear()
    {
        lock (SyncRoot)
        {
            _buffer.Clear();
        }
    }
    
    /// <summary>
    /// Applies the sensor's calibration, in the sensor's own frame.  Must not throw.
    /// </summary>
    protected abstract Vector3Double Correct(Vector3Double raw);
    
    /// <summary>
    /// Called with the uncalibrated value after a sample is stored.  Must not throw.
    /// </summary>
    /// <param name="raw"></param>
    protected virtual void OnSampleAccepted(Vector3Double raw)
    {
    }
    
    /// <summary>
    /// Multiplies component by component.
    /// </summary>
    protected static Vector3Double Scale(Vector3Double value, Vector3Double scale) =>
        new(value.X * scale.X, value.Y * scale.Y, value.Z * scale.Z);
}
