using System;
using System.Collections.Generic;

internal sealed class WeightedPool<T>
{
    private readonly List<(T value, long upperBound)> _entries = new();
    private long _totalWeight;

    public int Count => _entries.Count;

    public void Add(T value, int weight)
    {
        _totalWeight += weight;
        _entries.Add((value, _totalWeight));
    }

    public T Draw(Random random)
    {
        double roll = random.NextDouble() * _totalWeight;
        foreach (var (value, upperBound) in _entries)
        {
            if (roll < upperBound) return value;
        }

        return _entries[_entries.Count - 1].value;
    }
}
