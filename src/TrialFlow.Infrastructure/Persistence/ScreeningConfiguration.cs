using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrialFlow.Domain.Entities;

namespace TrialFlow.Infrastructure.Persistence;

public class ScreeningConfiguration : IEntityTypeConfiguration<Screening>
{
    public void Configure(EntityTypeBuilder<Screening> builder)
    {
        builder.HasKey(screening => screening.Id);

        builder.Property(screening => screening.ScreeningNumber)
            .ValueGeneratedOnAdd();

        builder.HasIndex(screening => screening.ScreeningNumber)
            .IsUnique();

        builder.Property(screening => screening.Age).IsRequired();
        builder.Property(screening => screening.InformedConsent).IsRequired();
        builder.Property(screening => screening.PreviouslyParticipatedInTrial).IsRequired();
        builder.Property(screening => screening.CurrentMedications).IsRequired(false);
        builder.Property(screening => screening.IsEligible).IsRequired();
        builder.Property(screening => screening.SubmittedAt).IsRequired();
    }
}
