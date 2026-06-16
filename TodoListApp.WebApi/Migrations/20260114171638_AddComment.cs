namespace TodoListApp.WebApi.Migrations;

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
#pragma warning disable CA1515
public partial class AddComment : Migration
#pragma warning restore CA1515
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

#pragma warning disable IDE0058
        migrationBuilder.DropForeignKey(
            name: "FK_CommentEntity_Tasks_TaskEntityId",
            table: "CommentEntity");

        migrationBuilder.DropPrimaryKey(
            name: "PK_CommentEntity",
            table: "CommentEntity");

        migrationBuilder.DropIndex(
            name: "IX_CommentEntity_TaskEntityId",
            table: "CommentEntity");

        migrationBuilder.DropColumn(
            name: "TaskEntityId",
            table: "CommentEntity");

        migrationBuilder.RenameTable(
            name: "CommentEntity",
            newName: "Comments");

        migrationBuilder.AddColumn<DateTime>(
            name: "CreatedAt",
            table: "Comments",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

        migrationBuilder.AddColumn<int>(
            name: "TaskId",
            table: "Comments",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "Text",
            table: "Comments",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: string.Empty);

        migrationBuilder.AddColumn<DateTime>(
            name: "UpdatedAt",
            table: "Comments",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "UserId",
            table: "Comments",
            type: "nvarchar(450)",
            maxLength: 450,
            nullable: false,
            defaultValue: string.Empty);

        migrationBuilder.AddPrimaryKey(
            name: "PK_Comments",
            table: "Comments",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_TaskId",
            table: "Comments",
            column: "TaskId");

        migrationBuilder.AddForeignKey(
            name: "FK_Comments_Tasks_TaskId",
            table: "Comments",
            column: "TaskId",
            principalTable: "Tasks",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        migrationBuilder.DropForeignKey(
            name: "FK_Comments_Tasks_TaskId",
            table: "Comments");

        migrationBuilder.DropPrimaryKey(
            name: "PK_Comments",
            table: "Comments");

        migrationBuilder.DropIndex(
            name: "IX_Comments_TaskId",
            table: "Comments");

        migrationBuilder.DropColumn(
            name: "CreatedAt",
            table: "Comments");

        migrationBuilder.DropColumn(
            name: "TaskId",
            table: "Comments");

        migrationBuilder.DropColumn(
            name: "Text",
            table: "Comments");

        migrationBuilder.DropColumn(
            name: "UpdatedAt",
            table: "Comments");

        migrationBuilder.DropColumn(
            name: "UserId",
            table: "Comments");

        migrationBuilder.RenameTable(
            name: "Comments",
            newName: "CommentEntity");

        migrationBuilder.AddColumn<int>(
            name: "TaskEntityId",
            table: "CommentEntity",
            type: "int",
            nullable: true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_CommentEntity",
            table: "CommentEntity",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_CommentEntity_TaskEntityId",
            table: "CommentEntity",
            column: "TaskEntityId");

        migrationBuilder.AddForeignKey(
            name: "FK_CommentEntity_Tasks_TaskEntityId",
            table: "CommentEntity",
            column: "TaskEntityId",
            principalTable: "Tasks",
            principalColumn: "Id");
    }
}
