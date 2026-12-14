using InfestCard.Services.Implementations;

namespace InfestCard.Tests;

public class QrScannerServiceTests
{
    [Fact]
    public void AcceptCode_RejectsRepeatedCodeUntilReset()
    {
        var scannerService = new QrScannerService();

        Assert.Equal("card-123", scannerService.AcceptCode(" card-123 "));
        Assert.Null(scannerService.AcceptCode("card-123"));

        scannerService.ResetAcceptedCode();

        Assert.Equal("card-123", scannerService.AcceptCode("card-123"));
    }
}
