using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDb>((services, o) => o.UseSqlite(
    services.GetRequiredService<IConfiguration>().GetConnectionString("Default") ?? "Data Source=tasks.db"));
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();
app.MapOpenApi();

app.MapGet("/api/tasks", async (AppDb db) =>
    await db.Tasks.OrderByDescending(t => t.Priority).ThenBy(t => t.Id).ToListAsync());

app.MapPost("/api/tasks", async (AppDb db, TaskItem task) =>
{
    if (string.IsNullOrWhiteSpace(task.Title) || task.Title.Length > 200 || task.Priority is < 1 or > 5)
        return Results.BadRequest("Title is required (max 200 characters) and priority must be 1 to 5.");

    db.Tasks.Add(task);
    await db.SaveChangesAsync();
    return Results.Created($"/api/tasks/{task.Id}", task);
});

app.Run();

public partial class Program { }
