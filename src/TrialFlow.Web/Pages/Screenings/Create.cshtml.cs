
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TrialFlow.Domain.Entities;
using TrialFlow.Infrastructure.Persistence;

namespace TrialFlow.Web.Pages.Screenings;

public class CreateModel(TrialFlowDbContext dbContext) : PageModel
{
    [BindProperty]
    [Range(1, 120)]
    public int Age { get; set; }

    [BindProperty]
    public bool InformedConsent { get; set; }

    [BindProperty]
    public bool PreviouslyParticipatedInTrial { get; set; }

    [BindProperty]
    public string? CurrentMedications { get; set; }

    public bool HasSubmitted { get; private set; }

    public bool IsEligible { get; private set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var screening = new Screening(
            Age,
            InformedConsent,
            PreviouslyParticipatedInTrial,
            CurrentMedications);

        IsEligible = screening.IsEligible;
        HasSubmitted = true;

        if (!IsEligible)
        {
            return Page();
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync();

        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE ScreeningSequences " +
            "SET NextNumber = NextNumber + 1 WHERE Id = 1");

        var sequence = await dbContext.ScreeningSequences
            .AsNoTracking()
            .SingleAsync(s => s.Id == 1);

        screening.AssignScreeningNumber(sequence.NextNumber - 1);

        dbContext.Screenings.Add(screening);

        await dbContext.SaveChangesAsync();

        await transaction.CommitAsync();

        return Page();
    }
}
