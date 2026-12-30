using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Tests.Scan;

/// <summary>Gefaelschter Scan-Client: liefert Vorschlaege oder einen Fehler und merkt sich, was gesendet wurde.</summary>
internal sealed class FakeScanApi : IScanApi
{
    public ApiFailure Failure { get; set; } = ApiFailure.None;

    public TimeSpan? RetryAfter { get; set; }

    public IReadOnlyList<ScanItem> Items { get; set; } = [new("Milch kaufen", "2026-12-31"), new("Oma anrufen", null)];

    /// <summary>Haelt den Aufruf an, bis der Test ihn freigibt oder das Token abbricht.</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>Die gesendeten Bilder; nach dem Scan muessen sie geleert sein.</summary>
    public List<byte[]> Sent { get; } = [];

    /// <summary>Kopie des Bildes zum Zeitpunkt des Sendens.</summary>
    public List<byte[]> SentCopies { get; } = [];

    public async Task<ApiResult<ScanResponse>> ScanAsync(Uri server, string token, byte[] image, CancellationToken cancellationToken)
    {
        Sent.Add(image);
        SentCopies.Add([.. image]);
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return Failure == ApiFailure.None
            ? new ApiResult<ScanResponse>(new ScanResponse(Items), ApiFailure.None)
            : new ApiResult<ScanResponse>(null, Failure, RetryAfter);
    }
}

/// <summary>Bereitet nicht wirklich vor: liefert eine neue Kopie mit Kennbyte oder wirft den eingestellten Fehler.</summary>
internal sealed class FakeScanImagePreparer : IScanImagePreparer
{
    public ScanImageError? Error { get; set; }

    public byte[] Prepare(ReadOnlySpan<byte> photo)
    {
        if (Error is { } error)
        {
            throw new ScanImageException(error);
        }

        return [0xFF, 0xD8, .. photo];
    }
}

/// <summary>Foto-Quelle mit einstellbarem Verhalten; zaehlt, wie oft die Kopie im Cache entfernt wurde.</summary>
internal sealed class FakeScanPhotoSource : IScanPhotoSource
{
    public bool CanTakePhoto { get; set; }

    /// <summary>Wahr: Der Nutzer bricht Kamera bzw. Auswahl ab.</summary>
    public bool UserCancels { get; set; }

    public Exception? Throws { get; set; }

    public int Calls { get; private set; }

    public int Released { get; private set; }

    public List<ScanPhoto> Handed { get; } = [];

    public Task<ScanPhoto?> TakePhotoAsync(CancellationToken cancellationToken) => Next();

    public Task<ScanPhoto?> PickImageAsync(CancellationToken cancellationToken) => Next();

    private Task<ScanPhoto?> Next()
    {
        Calls++;
        if (Throws is { } exception)
        {
            return Task.FromException<ScanPhoto?>(exception);
        }

        if (UserCancels)
        {
            return Task.FromResult<ScanPhoto?>(null);
        }

        var photo = new ScanPhoto([1, 2, 3, 4], () => Released++);
        Handed.Add(photo);
        return Task.FromResult<ScanPhoto?>(photo);
    }
}
