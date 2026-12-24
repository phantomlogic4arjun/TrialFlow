using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TrialFlow.Domain.Entities;
using TrialFlow.Infrastructure.Persistence;

namespace TrialFlow.Web.Pages.Screenings;

public class IndexModel(TrialFlowDbContext dbContext) : PageModel
{
    public IList<Screening> Screenings { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Screenings = await dbContext.Screenings
            .OrderByDescending(screening => screening.SubmittedAt)
            .ToListAsync();
    }
}
