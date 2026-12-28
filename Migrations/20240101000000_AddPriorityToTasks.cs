// (mock) EF Core Migration for priority column
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskApi.Migrations;

public partial class AddPriorityToTasks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Priority",
            table: "Tasks",
            type: "INTEGER",
            nullable: false,
            defaultValue: 3);

        migrationBuilder.Sql("CREATE INDEX IX_Tasks_Priority ON Tasks(Priority);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Priority", table: "Tasks");
    }
}