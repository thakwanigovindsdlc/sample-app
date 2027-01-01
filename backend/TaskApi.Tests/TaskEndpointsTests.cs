using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class TaskEndpointsTests : IDisposable
{
    private readonly string _dbFile = Path.Combine(Path.GetTempPath(), $"tasks-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public TaskEndpointsTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Default", $"Data Source={_dbFile};Pooling=False"));
        _client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDb>().Database.Migrate();
    }

    public void Dispose()
    {
        _factory.Dispose();
        File.Delete(_dbFile);
    }

    [Fact]
    public async Task New_task_gets_priority_3()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { title = "Write docs" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await response.Content.ReadFromJsonAsync<TaskItem>();
        Assert.Equal(3, task!.Priority);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Rejects_priority_outside_1_to_5(int priority)
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { title = "x", priority });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Lists_highest_priority_first()
    {
        await _client.PostAsJsonAsync("/api/tasks", new { title = "low", priority = 1 });
        await _client.PostAsJsonAsync("/api/tasks", new { title = "high", priority = 5 });
        var tasks = await _client.GetFromJsonAsync<List<TaskItem>>("/api/tasks");
        Assert.Equal(new[] { "high", "low" }, tasks!.Select(t => t.Title));
    }

    [Fact]
    public async Task Rejects_a_title_over_200_characters()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { title = new string('a', 201) });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
