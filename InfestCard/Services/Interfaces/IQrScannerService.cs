namespace InfestCard.Services.Interfaces;

public interface IQrScannerService
{
    string? AcceptCode(string? value);

    void ResetAcceptedCode();
}
