namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record PageRequest(int Number, int Size)
{
    public const int DefaultSize = 20;
    public const int MaxSize = 100;

    public const int MaxNumber = 1_000_000;

    public int Offset => (Number - 1) * Size;
}
