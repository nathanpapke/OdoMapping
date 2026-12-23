using System;
using OdoMapping.Core;
using OdoMapping.Core.Numerics;

namespace OrthoOrientation;

/// <summary>
/// Magnetic field from one magnetometer.  Any unit works (ROS uses tesla) if the calibration and
/// reference use the same one.
/// </summary>
public sealed class MagnetometerStream : VectorSensorStream
{
    private Vector3Double _hardIron = Vector3Double.Zero;
    private Vector3Double _softIronRow1 = Vector3Double.UnitX;
    private Vector3Double _softIronRow2 = Vector3Double.UnitY;
    private Vector3Double _softIronRow3 = Vector3Double.UnitZ;
    private double _expectedMagnitude;
    private double _magnitudeTolerance = double.PositiveInfinity;   // until a reference is set
    
    /// <inheritdoc cref="VectorSensorStream.VectorSensorStream(SensorMount, string, int)"/>
    public MagnetometerStream(
        SensorMount mount, string outputFrameId = "base_link", int capacity = DefaultCapacity)
        : base(mount, outputFrameId, capacity)
    {
    }
    
    /// <summary>
    /// Sets the calibration, <c>S * (raw − hardIron)</c>, for samples pushed from now on.  S is
    /// the 3×3 soft-iron matrix, passed as its rows.  Returns <c>false</c>, changing nothing, if a
    /// value is not finite.
    /// </summary>
    public bool SetCalibration(
        Vector3Double hardIron,
        Vector3Double softIronRow1,
        Vector3Double softIronRow2,
        Vector3Double softIronRow3)
    {
        if (!hardIron.IsFinite || !softIronRow1.IsFinite ||
            !softIronRow2.IsFinite || !softIronRow3.IsFinite)
        {
            return false;
        }
        
        lock (SyncRoot)
        {
            _hardIron = hardIron;
            _softIronRow1 = softIronRow1;
            _softIronRow2 = softIronRow2;
            _softIronRow3 = softIronRow3;
        }
        
        return true;
    }
    
    /// <summary>
    /// Sets the undisturbed field strength and how far a reading may be from it, both in the
    /// stream's unit.  Returns <c>false</c>, changing nothing, if a value is negative or not finite.
    /// </summary>
    public bool SetReference(double magnitude, double tolerance)
    {
        if (!double.IsFinite(magnitude) || magnitude < 0.0 ||
            !double.IsFinite(tolerance) || tolerance < 0.0)
        {
            return false;
        }
        
        lock (SyncRoot)
        {
            _expectedMagnitude = magnitude;
            _magnitudeTolerance = tolerance;
        }
        
        return true;
    }
    
    /// <summary>
    /// True if the field strength is outside the reference tolerance, or not finite.  Without a
    /// reference, every finite reading passes.
    /// </summary>
    public bool IsDisturbed(Vector3Double field)
    {
        lock (SyncRoot)
        {
            return !field.IsFinite ||
                   Math.Abs(field.Length() - _expectedMagnitude) > _magnitudeTolerance;
        }
    }
    
    /// <inheritdoc/>
    protected override Vector3Double Correct(Vector3Double raw)
    {
        Vector3Double centered = raw - _hardIron;
        return new Vector3Double(
            Vector3Double.Dot(_softIronRow1, centered),
            Vector3Double.Dot(_softIronRow2, centered),
            Vector3Double.Dot(_softIronRow3, centered));
    }
}
