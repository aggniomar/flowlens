using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowLens.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMergeCommitsAndBranchTips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMerge",
                table: "commits",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LastCommitSha",
                table: "branches",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsMerge",
                table: "commits");

            migrationBuilder.DropColumn(
                name: "LastCommitSha",
                table: "branches");
        }
    }
}
