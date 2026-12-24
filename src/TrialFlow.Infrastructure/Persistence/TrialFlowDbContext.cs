using Microsoft.EntityFrameworkCore;
using TrialFlow.Domain.Entities;

namespace TrialFlow.Infrastructure.Persistence;

public class TrialFlowDbContext(DbContextOptions<TrialFlowDbContext> options)
    : DbContext(options)
{
    public DbSet<Screening> Screenings => Set<Screening>();

    public DbSet<ScreeningSequence> ScreeningSequences =>
        Set<ScreeningSequence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TrialFlowDbContext).Assembly);

        modelBuilder.Entity<ScreeningSequence>()
            .HasKey(sequence => sequence.Id);
    }
}
