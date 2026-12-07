namespace NetPusula.Domain;

public static class NetCalculator
{
    public static decimal Calculate(int correct, int wrong, int blank, int questionCount, decimal? penaltyDivisor, ScoringMode scoringMode = ScoringMode.Penalized)
    {
        if (questionCount <= 0) throw new ArgumentOutOfRangeException(nameof(questionCount));
        ValidateScoring(scoringMode, penaltyDivisor);
        if (correct < 0 || wrong < 0 || blank < 0)
            throw new ArgumentOutOfRangeException(nameof(correct), "Answer counts cannot be negative.");
        if ((long)correct + wrong + blank > questionCount)
            throw new ArgumentException("Answer counts exceed the configured question count.");
        return scoringMode == ScoringMode.CorrectOnly ? correct : correct - wrong / penaltyDivisor!.Value;
    }
    internal static void ValidateScoring(ScoringMode mode, decimal? divisor)
    {
        if (mode == ScoringMode.Penalized)
        {
            if (divisor is null || divisor <= 0) throw new ArgumentOutOfRangeException(nameof(divisor));
        }
        else if (mode == ScoringMode.CorrectOnly)
        {
            if (divisor is not null) throw new ArgumentException("CorrectOnly must not have a penalty divisor.", nameof(divisor));
        }
        else throw new ArgumentOutOfRangeException(nameof(mode));
    }
}

