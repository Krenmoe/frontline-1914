namespace Frontline1914.Core;

/// <summary>Injectable d6 source so combat can be tested with a fixed sequence.</summary>
public interface IDice
{
    int RollD6();
}

public sealed class SystemDice : IDice
{
    private readonly Random _random;

    public SystemDice() : this(Random.Shared)
    {
    }

    public SystemDice(Random random)
    {
        _random = random;
    }

    public int RollD6() => _random.Next(1, 7);
}

/// <summary>Deterministic dice for tests. Throws if the sequence is exhausted.</summary>
public sealed class SequenceDice : IDice
{
    private readonly Queue<int> _rolls;

    public SequenceDice(params int[] rolls)
    {
        _rolls = new Queue<int>(rolls);
    }

    public int Remaining => _rolls.Count;

    public int RollD6()
    {
        if (_rolls.Count == 0)
        {
            throw new InvalidOperationException("SequenceDice has no rolls left.");
        }

        var value = _rolls.Dequeue();
        if (value is < 1 or > 6)
        {
            throw new InvalidOperationException($"Invalid d6 value {value}.");
        }

        return value;
    }
}
