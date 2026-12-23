using System.Globalization;

namespace OdoMapping.Core;

/// <summary>
/// A point in time, stored as a whole number of nanoseconds since the Unix epoch
/// (the same epoch ROS 2 uses for system time).
/// </summary>
/// <param name="Nanoseconds">Nanoseconds since the Unix epoch.</param>
public readonly record struct Timestamp(long Nanoseconds) : IComparable<Timestamp>
{
    public long Nanoseconds { get; init; } = Nanoseconds;
    
    /// <summary>
    /// Nanoseconds in one second.
    /// </summary>
    public const long NanosecondsPerSecond = 1_000_000_000L;
    
    /// <summary>
    /// The Unix epoch (zero nanoseconds).
    /// </summary>
    public static Timestamp Epoch => default;
    
    /// <summary>
    /// The earliest representable timestamp (about 1677).
    /// </summary>
    public static Timestamp MinValue => new(long.MinValue);
    
    /// <summary>
    /// The latest representable timestamp (about 2262).
    /// </summary>
    public static Timestamp MaxValue => new(long.MaxValue);
    
    /// <summary>
    /// Seconds since the epoch as a double.  Convenient for display and plotting, but at
    /// present-day epoch values a double resolves only about 0.2 µs.  Use
    /// <see cref="SecondsSince"/> for differences.
    /// </summary>
    public double Seconds => Nanoseconds / (double)NanosecondsPerSecond;
    
    // ------------------------------------------------------------------
    // Factories
    // ------------------------------------------------------------------
    
    /// <summary>
    /// Creates a timestamp from nanoseconds since the epoch.
    /// </summary>
    public static Timestamp FromNanoseconds(long nanoseconds) => new(nanoseconds);
    
    /// <summary>
    /// Creates a timestamp from seconds since the epoch, rounded to the nearest nanosecond.
    /// Subject to the precision limit described on <see cref="Seconds"/>.
    /// </summary>
    public static Timestamp FromSeconds(double seconds) =>
        new(checked((long)Math.Round(seconds * NanosecondsPerSecond)));
    
    /// <summary>
    /// Creates a timestamp from the two fields of ROS <c>builtin_interfaces/Time</c>.
    /// </summary>
    public static Timestamp FromRos(int seconds, uint nanoseconds)
    {
        if (nanoseconds >= NanosecondsPerSecond)
        {
            // Must not throw exception.
            nanoseconds = (uint)NanosecondsPerSecond - 1;
        }
        
        return new((long)seconds * NanosecondsPerSecond + nanoseconds);
    }
    
    /// <summary>
    /// Splits into the two fields of ROS <c>builtin_interfaces/Time</c>.  The nanoseconds
    /// field is always in [0, 1e9), so times before the epoch have a negative seconds
    /// field and a positive nanoseconds field, as ROS requires.
    /// </summary>
    public (int Seconds, uint Nanoseconds) ToRos()
    {
        (long seconds, long nanoseconds) = SplitSeconds();
        return (checked((int)seconds), (uint)nanoseconds);
    }
    
    // ------------------------------------------------------------------
    // Differences
    // ------------------------------------------------------------------
    
    /// <summary>
    /// Seconds elapsed since <paramref name="earlier"/>, at full nanosecond precision.
    /// Negative if <paramref name="earlier"/> is actually later.  Intended for filter time steps.
    /// </summary>
    public double SecondsSince(Timestamp earlier) =>
        (Nanoseconds - earlier.Nanoseconds) / (double)NanosecondsPerSecond;
    
    // ------------------------------------------------------------------
    // Ordering
    // ------------------------------------------------------------------
    
    /// <inheritdoc/>
    public int CompareTo(Timestamp other) => Nanoseconds.CompareTo(other.Nanoseconds);
    
    /// <summary>
    /// True if <paramref name="a"/> is earlier than <paramref name="b"/>.
    /// </summary>
    public static bool operator <(Timestamp a, Timestamp b) =>
        a.Nanoseconds < b.Nanoseconds;
    
    /// <summary>
    /// True if <paramref name="a"/> is later than <paramref name="b"/>.
    /// </summary>
    public static bool operator >(Timestamp a, Timestamp b) =>
        a.Nanoseconds > b.Nanoseconds;
    
    /// <summary>
    /// True if <paramref name="a"/> is earlier than or equal to <paramref name="b"/>.
    /// </summary>
    public static bool operator <=(Timestamp a, Timestamp b) =>
        a.Nanoseconds <= b.Nanoseconds;
    
    /// <summary>
    /// True if <paramref name="a"/> is later than or equal to <paramref name="b"/>.
    /// </summary>
    public static bool operator >=(Timestamp a, Timestamp b) =>
        a.Nanoseconds >= b.Nanoseconds;
    
    // ------------------------------------------------------------------
    // Arithmetic
    // ------------------------------------------------------------------
    
    /// <summary>
    /// The duration between two timestamps.  Truncated toward zero to <see cref="TimeSpan"/>'s
    /// 100 ns resolution; use <see cref="SecondsSince"/> when that matters.
    /// </summary>
    public static TimeSpan operator -(Timestamp left, Timestamp right) =>
        TimeSpan.FromTicks(checked(left.Nanoseconds - right.Nanoseconds) / TimeSpan.NanosecondsPerTick);
    
    /// <summary>
    /// A timestamp <paramref name="duration"/> after <paramref name="time"/>.  Exact.
    /// </summary>
    public static Timestamp operator +(Timestamp time, TimeSpan duration) =>
        new(checked(time.Nanoseconds + duration.Ticks * TimeSpan.NanosecondsPerTick));
    
    /// <summary>
    /// A timestamp <paramref name="duration"/> before <paramref name="time"/>.  Exact.
    /// </summary>
    public static Timestamp operator -(Timestamp time, TimeSpan duration) =>
        new(checked(time.Nanoseconds - duration.Ticks * TimeSpan.NanosecondsPerTick));
    
    // ------------------------------------------------------------------
    // Formatting
    // ------------------------------------------------------------------
    
    /// <summary>
    /// Formats as seconds with nine decimal places (for example <c>1795847123.004000500</c>),
    /// matching how ROS tools print time. Built from the integer parts, so no precision is lost.
    /// </summary>
    public override string ToString()
    {
        (long seconds, long nanoseconds) = SplitSeconds();
        return seconds.ToString(CultureInfo.InvariantCulture) + "." +
               nanoseconds.ToString("D9", CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// Floor division: the nanosecond part is always in [0, 1e9), even before the epoch.
    /// C#'s / and % truncate toward zero, so negative values need adjusting.
    /// </summary>
    private (long Seconds, long Nanoseconds) SplitSeconds()
    {
        long seconds = Math.DivRem(Nanoseconds, NanosecondsPerSecond, out long remainder);
        if (remainder < 0)
        {
            seconds--;
            remainder += NanosecondsPerSecond;
        }
        
        return (seconds, remainder);
    }
}
