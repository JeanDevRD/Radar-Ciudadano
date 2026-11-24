using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RadarCiudadano.Infraestructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSuggestedIncidentToReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SuggestedIncidentId",
                table: "Reports",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reports_SuggestedIncidentId",
                table: "Reports",
                column: "SuggestedIncidentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Reports_Incidents_SuggestedIncidentId",
                table: "Reports",
                column: "SuggestedIncidentId",
                principalTable: "Incidents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reports_Incidents_SuggestedIncidentId",
                table: "Reports");

            migrationBuilder.DropIndex(
                name: "IX_Reports_SuggestedIncidentId",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "SuggestedIncidentId",
                table: "Reports");
        }
    }
}
