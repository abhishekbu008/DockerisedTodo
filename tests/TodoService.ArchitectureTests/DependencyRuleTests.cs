using NetArchTest.Rules;
using TodoService.Application.Abstractions;
using TodoService.Domain.Entities;
using Xunit;

namespace TodoService.ArchitectureTests;

/// <summary>
/// Enforces the Clean Architecture dependency rules so layering cannot rot silently:
/// Domain depends on nothing outward; Application depends on Domain only;
/// Infrastructure/Api are outer layers that depend inward.
/// </summary>
public class DependencyRuleTests
{
    private static readonly string[] OuterLayerNamespaces =
    [
        "TodoService.Application",
        "TodoService.Infrastructure",
        "TodoService.Api",
    ];

    [Fact]
    public void Domain_HasNoDependencyOnOuterLayers()
    {
        var result = Types.InAssembly(typeof(Todo).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(OuterLayerNamespaces)
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Domain references outer layers: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Domain_HasNoDependencyOnFrameworks()
    {
        var result = Types.InAssembly(typeof(Todo).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Microsoft.Extensions",
                "FluentValidation")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Domain references frameworks: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Application_HasNoDependencyOnOuterLayers()
    {
        var result = Types.InAssembly(typeof(ITodoRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("TodoService.Infrastructure", "TodoService.Api")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Application references outer layers: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Application_HasNoDependencyOnInfrastructureFrameworks()
    {
        var result = Types.InAssembly(typeof(ITodoRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Application references infrastructure frameworks: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Infrastructure_HasNoDependencyOnApi()
    {
        var result = Types.InAssembly(typeof(TodoService.Infrastructure.Persistence.TodoRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOn("TodoService.Api")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Infrastructure references the API layer: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}