using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CBESpeakerManager.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionRoom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Room",
                table: "Sessions",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Room",
                table: "Sessions");
        }
    }
}
