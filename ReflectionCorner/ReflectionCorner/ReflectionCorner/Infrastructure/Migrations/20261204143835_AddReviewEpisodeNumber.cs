using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReflectionCorner.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewEpisodeNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EpisodeNumber",
                table: "Reviews",
                type: "integer",
                nullable: true);

            // Backfill from the "Episode N: Name" title format used for episodes (ReviewType.Episode = 3).
            migrationBuilder.Sql(
                """
                UPDATE "Reviews"
                SET "EpisodeNumber" = CAST(substring("Title" from '^Episode\s+(\d+):') AS integer)
                WHERE "Type" = 3 AND "Title" ~ '^Episode\s+\d+:';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EpisodeNumber",
                table: "Reviews");
        }
    }
}
