using System.Net;
using System.Text.Json;
using TodoService.IntegrationTests.Support;
using Xunit;

namespace TodoService.IntegrationTests;

/// <summary>
/// Pagination, role-based authorization and health endpoint coverage for
/// <see cref="TodoApiTests"/> (companion partial file).
/// </summary>
public sealed partial class TodoApiTests
{
    [Fact]
    public async Task GetTodos_ReturnsPagedResults()
    {
        for (var i = 1; i <= 3; i++)
        {
            await _user.PostAsync("/api/todos", JsonContent(new { title = $"paged todo {i}" }));
        }

        var response = await _user.GetAsync("/api/todos?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        Assert.Equal(1, root.GetProperty("page").GetInt32());
        Assert.Equal(2, root.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, root.GetProperty("items").GetArrayLength());
        Assert.True(root.GetProperty("totalCount").GetInt32() >= 3);
        Assert.True(root.GetProperty("totalPages").GetInt32() >= 2);
    }

    [Fact]
    public async Task GetTodos_PageSizeTooLarge_Returns400()
    {
        var response = await _user.GetAsync("/api/todos?page=1&pageSize=500");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTodo_AsAdmin_RemovesTodo()
    {
        using var created = await CreateTodoAsync("delete me");
        var id = created.RootElement.GetProperty("id").GetGuid();

        var delete = await _admin.DeleteAsync($"/api/todos/{id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await _user.GetAsync($"/api/todos/{id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task DeleteTodo_AsNonAdmin_Returns403()
    {
        using var created = await CreateTodoAsync("forbidden delete");
        var id = created.RootElement.GetProperty("id").GetGuid();

        var delete = await _user.DeleteAsync($"/api/todos/{id}");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Request_WithoutAuthentication_Returns401()
    {
        var response = await _anonymous.GetAsync("/api/todos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoints_RespondWithoutAuthentication()
    {
        var live = await _anonymous.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);

        var ready = await _anonymous.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }
}