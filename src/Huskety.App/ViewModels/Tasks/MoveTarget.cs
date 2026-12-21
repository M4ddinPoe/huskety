namespace Huskety.App.ViewModels.Tasks;

/// <summary>Eine Liste (oder der Eingang), in die eine Aufgabe verschoben werden kann.</summary>
public sealed record MoveTarget(Guid Id, string Name);
