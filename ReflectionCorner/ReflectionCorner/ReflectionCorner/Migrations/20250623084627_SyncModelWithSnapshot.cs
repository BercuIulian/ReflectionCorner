using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReflectionCorner.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelWithSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Reviews_IsPublic",
                table: "Reviews",
                column: "IsPublic");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Title",
                table: "Reviews",
                column: "Title");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Type",
                table: "Reviews",
                column: "Type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_IsPublic",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_Title",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_Type",
                table: "Reviews");
        }
    }
}
