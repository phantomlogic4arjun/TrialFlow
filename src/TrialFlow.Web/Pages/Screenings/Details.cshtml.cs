using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TrialFlow.Domain.Entities;
using TrialFlow.Infrastructure.Persistence;

namespace TrialFlow.Web.Pages.Screenings;

public class DetailsModel(TrialFlowDbContext dbContext) : PageModel
{
    public Screening? Screening { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Screening = await dbContext.Screenings
            .FirstOrDefaultAsync(screening => screening.Id == id);

        if (Screening is null)
        {
            return NotFound();
        }

        return Page();
    }
}
