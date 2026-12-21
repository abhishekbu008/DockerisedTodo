using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoService.Domain.Entities;

namespace TodoService.Infrastructure.Persistence.Configurations;

/// <summary>Fluent API configuration for <see cref="Todo"/> (table shape, lengths, indexes).</summary>
public sealed class TodoConfiguration : IEntityTypeConfiguration<Todo>
{
    public void Configure(EntityTypeBuilder<Todo> builder)
    {
        builder.ToTable("Todos");

        builder.HasKey(todo => todo.Id);

        // Ids are assigned by the domain (GUID v7 — time-ordered, index-friendly).
        builder.Property(todo => todo.Id)
            .ValueGeneratedNever();

        builder.Property(todo => todo.Title)
            .IsRequired()
            .HasMaxLength(Todo.MaxTitleLength);

        builder.Property(todo => todo.Description)
            .HasMaxLength(Todo.MaxDescriptionLength);

        builder.Property(todo => todo.CreatedAt)
            .IsRequired();

        builder.Property(todo => todo.UpdatedAt)
            .IsRequired();

        // Supports "filter by completion state" and "list newest first" queries.
        builder.HasIndex(todo => new { todo.IsCompleted, todo.CreatedAt })
            .HasDatabaseName("IX_Todos_IsCompleted_CreatedAt");
    }
}