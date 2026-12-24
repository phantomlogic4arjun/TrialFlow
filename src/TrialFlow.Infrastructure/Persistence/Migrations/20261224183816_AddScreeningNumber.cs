using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrialFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScreeningNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ScreeningNumber",
                table: "Screenings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ScreeningSequences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NextNumber = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScreeningSequences", x => x.Id);
                });

            migrationBuilder.Sql("""
                UPDATE Screenings
                SET ScreeningNumber = (
                    SELECT COUNT(*)
                    FROM Screenings AS earlier
                    WHERE earlier.SubmittedAt < Screenings.SubmittedAt
                    OR (
                        earlier.SubmittedAt = Screenings.SubmittedAt
                        AND earlier.Id <= Screenings.Id
                    )
                );

                INSERT INTO ScreeningSequences (Id, NextNumber)
                SELECT 1, COALESCE(MAX(ScreeningNumber), 0) + 1
                FROM Screenings;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Screenings_ScreeningNumber",
                table: "Screenings",
                column: "ScreeningNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScreeningSequences");

            migrationBuilder.DropIndex(
                name: "IX_Screenings_ScreeningNumber",
                table: "Screenings");

            migrationBuilder.DropColumn(
                name: "ScreeningNumber",
                table: "Screenings");
        }
    }
}
