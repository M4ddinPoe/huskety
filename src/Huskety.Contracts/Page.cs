namespace Huskety.Contracts;

/// <summary>Eine Seite einer Liste. <paramref name="NextCursor"/> ist null auf der letzten Seite.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, string? NextCursor);
