using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CBESpeakerManager.Migrations
{
    /// <inheritdoc />
    public partial class AddProgramsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Programs",
                columns: table => new
                {
                    ProgramId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Programs", x => x.ProgramId);
                });
            
            // Seed existing programs
            migrationBuilder.Sql(@"
                INSERT INTO Programs (Name, IsActive) VALUES ('Energy Executive Course', 1);
                INSERT INTO Programs (Name, IsActive) VALUES ('Energy Executive Summit', 1);
                INSERT INTO Programs (Name, IsActive) VALUES ('Legislative Energy Horizon Institute', 1);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Programs");
        }
    }
}
