namespace Huskety.App.Application.Account;

/// <summary>Geprueft Serveradresse, auf Schema und Host gekuerzt (die API haengt unter /api/v1 daran).</summary>
/// <param name="Address">Normalisierte Adresse; null bei <see cref="AddressStatus.Invalid"/>.</param>
/// <param name="Status">Ob und unter welchen Bedingungen die Adresse genutzt werden darf.</param>
public sealed record AddressCheck(Uri? Address, AddressStatus Status);
