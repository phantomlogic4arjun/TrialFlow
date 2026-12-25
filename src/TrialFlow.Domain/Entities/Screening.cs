namespace TrialFlow.Domain.Entities;

public class Screening
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public int ScreeningNumber { get; private set; }

    public int Age { get; private set; }

    public bool InformedConsent { get; private set; }

    public bool PreviouslyParticipatedInTrial { get; private set; }

    public string? CurrentMedications { get; private set; }

    public bool IsEligible { get; private set; }

    public DateTime SubmittedAt { get; private set; }

    private Screening()
    {
    }

    public Screening(
        int age,
        bool informedConsent,
        bool previouslyParticipatedInTrial)
    {
        Age = age;
        InformedConsent = informedConsent;
        PreviouslyParticipatedInTrial = previouslyParticipatedInTrial;

        IsEligible = age >= 18
            && age <= 65
            && informedConsent
            && !previouslyParticipatedInTrial;

        SubmittedAt = DateTime.UtcNow;
    }

    public Screening(
        int age,
        bool informedConsent,
        bool previouslyParticipatedInTrial,
        string? currentMedications)
        : this(age, informedConsent, previouslyParticipatedInTrial)
    {
        CurrentMedications = string.IsNullOrWhiteSpace(currentMedications)
            ? null
            : currentMedications.Trim();
    }

    public void AssignScreeningNumber(int number)
    {
        if (number <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(number));
        }

        if (ScreeningNumber != 0)
        {
            throw new InvalidOperationException(
                "A screening number has already been assigned.");
        }

        ScreeningNumber = number;
    }
}
