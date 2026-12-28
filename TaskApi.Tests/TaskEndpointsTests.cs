// (mock) xUnit tests for TaskEndpoints
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskApi;
using TaskApi.Models;

namespace TaskApi.Tests;

public class TaskEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TaskEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetTasks_ReturnsEmptyList_WhenNoTasks()
    {
        var response = await _client.GetAsync("/api/tasks");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var tasks = await response.Content.ReadFromJsonAsync<TaskItem[]>();
        tasks.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateTask_ReturnsCreated_WithValidInput()
    {
        var request = new { Title = "Test task", Priority = 3 };
        var response = await _client.PostAsJsonAsync("/api/tasks", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var task = await response.Content.ReadFromJsonAsync<TaskItem>();
        task.Should().NotBeNull();
        task!.Title.Should().Be("Test task");
        task.Priority.Should().Be(3);
    }

    [Fact]
    public async Task CreateTask_ReturnsValidationError_WhenTitleEmpty()
    {
        var request = new { Title = "", Priority = 3 };
        var response = await _client.PostAsJsonAsync("/api/tasks", request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateTask_ReturnsOk_WhenTaskExists()
    {
        var create = await _client.PostAsJsonAsync("/api/tasks", new { Title = "To update", Priority = 2 });
        var created = await create.Content.ReadFromJsonAsync<TaskItem>();
        var response = await _client.PutAsJsonAsync($"/api/tasks/{created!.Id}", new { Title = "Updated", IsDone = true });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskItem>();
        updated!.Title.Should().Be("Updated");
        updated.IsDone.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteTask_ReturnsNoContent_WhenTaskExists()
    {
        var create = await _client.PostAsJsonAsync("/api/tasks", new { Title = "To delete" });
        var created = await create.Content.ReadFromJsonAsync<TaskItem>();
        var response = await _client.DeleteAsync($"/api/tasks/{created!.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}