namespace Huskety.App.ViewModels.Lists;

/// <summary>Auswahlpunkt "In Ordner": ein Ordner oder (<paramref name="Id"/> = <c>null</c>) kein Ordner.</summary>
public sealed record FolderChoice(Guid? Id, string Name);
