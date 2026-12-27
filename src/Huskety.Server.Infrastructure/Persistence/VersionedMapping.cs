using System.Linq.Expressions;
using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Bildet <see cref="Versioned{T}"/> auf drei Spalten ab: <c>name_value</c>, <c>name_changed_at</c>, <c>name_device</c>.</summary>
internal static class VersionedMapping
{
    private const int _deviceMaxLength = 64;

    public static EntityTypeBuilder<TEntity> HasVersioned<TEntity, T>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, Versioned<T>>> property,
        string column,
        string? columnType = null)
        where TEntity : class
    {
        builder.ComplexProperty(property, complex =>
        {
            var value = complex.Property(versioned => versioned.Value).HasColumnName(column + "_value");
            if (columnType is not null)
            {
                value.HasColumnType(columnType);
            }

            Common(complex, column);
        });
        return builder;
    }

    public static EntityTypeBuilder<TEntity> HasVersionedText<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, Versioned<string>>> property,
        string column,
        int maxLength)
        where TEntity : class
    {
        builder.ComplexProperty(property, complex =>
        {
            complex.Property(versioned => versioned.Value).HasColumnName(column + "_value").HasMaxLength(maxLength).IsRequired();
            Common(complex, column);
        });
        return builder;
    }

    public static EntityTypeBuilder<TEntity> HasVersionedOptionalText<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, Versioned<string?>>> property,
        string column,
        int? maxLength)
        where TEntity : class
    {
        builder.ComplexProperty(property, complex =>
        {
            var value = complex.Property(versioned => versioned.Value).HasColumnName(column + "_value").IsRequired(false);
            if (maxLength is { } length)
            {
                value.HasMaxLength(length);
            }

            Common(complex, column);
        });
        return builder;
    }

    private static void Common<T>(ComplexPropertyBuilder<Versioned<T>> complex, string column)
    {
        complex.Property(versioned => versioned.ChangedAt).HasColumnName(column + "_changed_at");
        complex.Property(versioned => versioned.Device).HasColumnName(column + "_device").HasMaxLength(_deviceMaxLength).IsRequired();
    }
}
