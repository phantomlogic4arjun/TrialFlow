using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrialFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SddProposal_20261225011350 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrentMedications",
                table: "Screenings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentMedications",
                table: "Screenings");
        }
    }
}
