namespace OdoMapping.Core;

public sealed class TimedBuffer<T>
    where T : struct
{
    private readonly Timestamp[] _stamps;
    private readonly T[] _values;
    private int _start;   // array index of the oldest entry
    private int _count;
    
    /// <summary>
    /// Creates a buffer.  Interpolation needs two entries, so that is the minimum.
    /// </summary>
    public TimedBuffer(int capacity)
    {
        int size = Math.Max(capacity, 2);
        _stamps = new Timestamp[size];
        _values = new T[size];
    }
    
    /// <summary>
    /// Timestamp of the newest entry, or <c>null</c> if empty.
    /// </summary>
    public Timestamp? NewestStamp => _count == 0 ? null : _stamps[IndexOf(_count - 1)];
    
    /// <summary>
    /// Adds an entry.  Returns <c>false</c> unless it is newer than the newest one.
    /// </summary>
    public bool TryAdd(Timestamp stamp, T value)
    {
        if (_count > 0 && stamp <= _stamps[IndexOf(_count - 1)])
        {
            return false;
        }

        if (_count == _stamps.Length)
        {
            _start = IndexOf(1);
            _count--;
        }

        int index = IndexOf(_count);
        _stamps[index] = stamp;
        _values[index] = value;
        _count++;
        return true;
    }
    
    /// <summary>
    /// Gets the newest entry.  Returns <c>false</c> if empty.
    /// </summary>
    public bool TryGetLatest(out T value)
    {
        value = _count == 0 ? default : _values[IndexOf(_count - 1)];
        return _count > 0;
    }
    
    /// <summary>
    /// Finds the entries on either side of <paramref name="t"/>, and how far between them, it
    /// lies (0 to 1).  Returns <c>false</c> if <paramref name="t"/> is outside the stored range.
    /// </summary>
    public bool TryGetNeighbors(Timestamp t, out T before, out T after, out double fraction)
    {
        before = default;
        after = default;
        fraction = 0.0;
        
        if (_count == 0 || t < _stamps[IndexOf(0)] || t > _stamps[IndexOf(_count - 1)])
        {
            return false;
        }
        
        // Binary search for the first entry at or after t.
        int low = 0;
        int high = _count - 1;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (_stamps[IndexOf(middle)] < t)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }
        
        int next = IndexOf(low);
        after = _values[next];
        if (_stamps[next] == t)
        {
            before = after;
            return true;
        }
        
        // Not an exact hit, so t is later than the oldest entry and low is at least 1.
        int previous = IndexOf(low - 1);
        before = _values[previous];
        fraction = t.SecondsSince(_stamps[previous]) / _stamps[next].SecondsSince(_stamps[previous]);
        return true;
    }
    
    /// <summary>
    /// Removes every entry.
    /// </summary>
    public void Clear()
    {
        _start = 0;
        _count = 0;
    }
    
    private int IndexOf(int position) => (_start + position) % _stamps.Length;
}
