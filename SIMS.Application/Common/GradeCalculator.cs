namespace SIMS.Application.Common;

// Centralize score calculation here. The 20/30/50 weights are assumptions and can be adjusted to school policy.
public static class GradeCalculator
{
    public const double ProcessWeight = 0.2;
    public const double MidtermWeight = 0.3;
    public const double FinalWeight = 0.5;

    public static double? CalculateTotal(double? process, double? midterm, double? final)
    {
        if (process is null || midterm is null || final is null) return null;
        return Math.Round(
            process.Value * ProcessWeight + midterm.Value * MidtermWeight + final.Value * FinalWeight, 1);
    }

    public static double ToScale4(double total10) => total10 switch
    {
        >= 8.5 => 4.0,
        >= 8.0 => 3.5,
        >= 7.0 => 3.0,
        >= 6.5 => 2.5,
        >= 5.5 => 2.0,
        >= 5.0 => 1.5,
        >= 4.0 => 1.0,
        _ => 0.0
    };

    public static string ToLetter(double total10) => total10 switch
    {
        >= 8.5 => "A",
        >= 8.0 => "B+",
        >= 7.0 => "B",
        >= 6.5 => "C+",
        >= 5.5 => "C",
        >= 5.0 => "D+",
        >= 4.0 => "D",
        _ => "F"
    };

    // CPA = sum(4-point score x credits) / total credits.
    public static double CalculateCpa(IEnumerable<(double Score4, int Credits)> items)
    {
        var list = items.ToList();
        var totalCredits = list.Sum(i => i.Credits);
        if (totalCredits == 0) return 0;
        return Math.Round(list.Sum(i => i.Score4 * i.Credits) / totalCredits, 2);
    }
}
