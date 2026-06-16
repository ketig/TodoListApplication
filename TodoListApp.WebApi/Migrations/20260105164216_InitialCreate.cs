#nullable disable
#pragma warning disable IDE0058

namespace TodoListApp.WebApi.Migrations;

using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Migrations;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TodoLists",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                OwnerId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TodoLists", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tasks",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                DueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                AssigneeId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TodoListId = table.Column<int>(type: "int", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tasks", x => x.Id);
                table.ForeignKey(
                    name: "FK_Tasks_TodoLists_TodoListId",
                    column: x => x.TodoListId,
                    principalTable: "TodoLists",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CommentEntity",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TaskEntityId = table.Column<int>(type: "int", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CommentEntity", x => x.Id);
                table.ForeignKey(
                    name: "FK_CommentEntity_Tasks_TaskEntityId",
                    column: x => x.TaskEntityId,
                    principalTable: "Tasks",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "TaskTagEntity",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TaskEntityId = table.Column<int>(type: "int", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TaskTagEntity", x => x.Id);
                table.ForeignKey(
                    name: "FK_TaskTagEntity_Tasks_TaskEntityId",
                    column: x => x.TaskEntityId,
                    principalTable: "Tasks",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_CommentEntity_TaskEntityId",
            table: "CommentEntity",
            column: "TaskEntityId");

        migrationBuilder.CreateIndex(
            name: "IX_Tasks_TodoListId",
            table: "Tasks",
            column: "TodoListId");

        migrationBuilder.CreateIndex(
            name: "IX_TaskTagEntity_TaskEntityId",
            table: "TaskTagEntity",
            column: "TaskEntityId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CommentEntity");

        migrationBuilder.DropTable(
            name: "TaskTagEntity");

        migrationBuilder.DropTable(
            name: "Tasks");

        migrationBuilder.DropTable(
            name: "TodoLists");
    }
}
