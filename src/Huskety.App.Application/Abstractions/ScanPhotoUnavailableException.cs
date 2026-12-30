namespace Huskety.App.Application.Abstractions;

/// <summary>Auf dem Geraet gibt es keine App, die ein Foto aufnehmen oder ein Bild auswaehlen kann.</summary>
public sealed class ScanPhotoUnavailableException : Exception
{
    public ScanPhotoUnavailableException()
        : base("No app to take or pick a photo is available.")
    {
    }

    public ScanPhotoUnavailableException(Exception inner)
        : base("No app to take or pick a photo is available.", inner)
    {
    }
}
