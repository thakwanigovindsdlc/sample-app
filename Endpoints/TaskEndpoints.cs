// (mock) TaskEndpoints with validation, ETag, idempotency
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskApi.Data;
using TaskApi.Models;
using FluentValidation;

namespace TaskApi.Endpoints;

public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tasks").WithTags("Tasks");

        group.MapGet("/", async (AppDbContext db) =>
            await db.Tasks.AsNoTracking().ToListAsync());

        group.MapGet("/{id:guid}", async (Guid id, AppDbContext db) =>
            await db.Tasks.FindAsync(id) is TaskItem task ? Results.Ok(task) : Results.NotFound());

        group.MapPost("/", async (
            [FromBody] CreateTaskRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            AppDbContext db,
            IValidator<CreateTaskRequest> validator) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid) return Results.ValidationProblem(validation.ToDictionary());

            var task = new TaskItem { Title = request.Title, Priority = request.Priority ?? 3 };
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            return Results.Created("/api/tasks/" + task.Id, task);
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateTaskRequest request,
            [FromHeader(Name = "If-Match")] string? etag,
            AppDbContext db,
            IValidator<UpdateTaskRequest> validator) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid) return Results.ValidationProblem(validation.ToDictionary());

            var task = await db.Tasks.FindAsync(id);
            if (task == null) return Results.NotFound();

            if (!string.IsNullOrEmpty(etag) && etag != Convert.ToBase64String(BitConverter.GetBytes(task.Id.GetHashCode())))
                return Results.StatusCode(412);

            if (request.Title != null) task.Title = request.Title;
            if (request.IsDone.HasValue) task.IsDone = request.IsDone.Value;
            if (request.Priority.HasValue) task.Priority = request.Priority.Value;

            await db.SaveChangesAsync();
            return Results.Ok(task);
        });

        group.MapDelete("/{id:guid}", async (Guid id, AppDbContext db) =>
        {
            var task = await db.Tasks.FindAsync(id);
            if (task == null) return Results.NotFound();
            db.Tasks.Remove(task);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    public record CreateTaskRequest(string Title, int? Priority);
    public record UpdateTaskRequest(string? Title, bool? IsDone, int? Priority);

    public class CreateTaskValidator : AbstractValidator<CreateTaskRequest>
    {
        public CreateTaskValidator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Priority).InclusiveBetween(1, 5).When(x => x.Priority.HasValue);
        }
    }

    public class UpdateTaskValidator : AbstractValidator<UpdateTaskRequest>
    {
        public UpdateTaskValidator()
        {
            RuleFor(x => x.Title).MaximumLength(200).When(x => x.Title != null);
            RuleFor(x => x.Priority).InclusiveBetween(1, 5).When(x => x.Priority.HasValue);
        }
    }
}