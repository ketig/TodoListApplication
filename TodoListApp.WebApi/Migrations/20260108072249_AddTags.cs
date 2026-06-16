#nullable disable

namespace TodoListApp.WebApi.Migrations;

using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Migrations;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class AddTags : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
#pragma warning disable IDE0058
        migrationBuilder.DropForeignKey(
            name: "FK_TaskTagEntity_Tasks_TaskEntityId",
            table: "TaskTagEntity");

        migrationBuilder.DropPrimaryKey(
            name: "PK_TaskTagEntity",
            table: "TaskTagEntity");

        migrationBuilder.DropIndex(
            name: "IX_TaskTagEntity_TaskEntityId",
            table: "TaskTagEntity");

        migrationBuilder.DropColumn(
            name: "TaskEntityId",
            table: "TaskTagEntity");

        migrationBuilder.RenameTable(
            name: "TaskTagEntity",
            newName: "TaskTags");

        migrationBuilder.AddColumn<int>(
            name: "TagId",
            table: "TaskTags",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "TaskId",
            table: "TaskTags",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddPrimaryKey(
            name: "PK_TaskTags",
            table: "TaskTags",
            column: "Id");

        migrationBuilder.CreateTable(
            name: "Tags",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tags", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TaskTags_TagId",
            table: "TaskTags",
            column: "TagId");

        migrationBuilder.CreateIndex(
            name: "IX_TaskTags_TaskId",
            table: "TaskTags",
            column: "TaskId");

        migrationBuilder.AddForeignKey(
            name: "FK_TaskTags_Tags_TagId",
            table: "TaskTags",
            column: "TagId",
            principalTable: "Tags",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_TaskTags_Tasks_TaskId",
            table: "TaskTags",
            column: "TaskId",
            principalTable: "Tasks",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
#pragma warning restore IDE0058
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
#pragma warning disable IDE0058
        migrationBuilder.DropForeignKey(
            name: "FK_TaskTags_Tags_TagId",
            table: "TaskTags");

        migrationBuilder.DropForeignKey(
            name: "FK_TaskTags_Tasks_TaskId",
            table: "TaskTags");

        migrationBuilder.DropTable(
            name: "Tags");

        migrationBuilder.DropPrimaryKey(
            name: "PK_TaskTags",
            table: "TaskTags");

        migrationBuilder.DropIndex(
            name: "IX_TaskTags_TagId",
            table: "TaskTags");

        migrationBuilder.DropIndex(
            name: "IX_TaskTags_TaskId",
            table: "TaskTags");

        migrationBuilder.DropColumn(
            name: "TagId",
            table: "TaskTags");

        migrationBuilder.DropColumn(
            name: "TaskId",
            table: "TaskTags");

        migrationBuilder.RenameTable(
            name: "TaskTags",
            newName: "TaskTagEntity");

        migrationBuilder.AddColumn<int>(
            name: "TaskEntityId",
            table: "TaskTagEntity",
            type: "int",
            nullable: true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_TaskTagEntity",
            table: "TaskTagEntity",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_TaskTagEntity_TaskEntityId",
            table: "TaskTagEntity",
            column: "TaskEntityId");

        migrationBuilder.AddForeignKey(
            name: "FK_TaskTagEntity_Tasks_TaskEntityId",
            table: "TaskTagEntity",
            column: "TaskEntityId",
            principalTable: "Tasks",
            principalColumn: "Id");
#pragma warning restore IDE0058
    }
}
