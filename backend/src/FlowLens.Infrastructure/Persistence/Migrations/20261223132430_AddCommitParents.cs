using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowLens.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCommitParents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ParentShas",
                table: "commits",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ParentShas",
                table: "commits");
        }
    }
}
