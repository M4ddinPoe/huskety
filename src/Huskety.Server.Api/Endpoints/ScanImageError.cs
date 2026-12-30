namespace Huskety.Server.Api.Endpoints;

/// <summary>Warum <see cref="ScanImageReader"/> kein Bild liefert.</summary>
internal enum ScanImageError
{
    None,

    /// <summary>Der Rumpf ist kein <c>multipart/form-data</c> mit gueltiger Grenze.</summary>
    NotMultipart,

    /// <summary>Das Formular ist beschaedigt.</summary>
    Malformed,

    /// <summary>Das Feld <c>image</c> fehlt.</summary>
    Missing,

    /// <summary>Das Bild oder der ganze Rumpf ist zu gross.</summary>
    TooLarge,
}
