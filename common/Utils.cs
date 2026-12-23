using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class Utils
{
    public readonly record struct CallDuration<T>(long Us, T Result);

    /// <summary>Calls function and returns the result as well as the elapsed microseconds.</summary>
    public static CallDuration<T> Duration<T>(Func<T> function)
    {
        ulong startTime = Time.GetTicksUsec();
        T result = function();
        return new CallDuration<T>((long)(Time.GetTicksUsec() - startTime), result);
    }

    public static double Average(IEnumerable<long> values) => values.Average();
}
