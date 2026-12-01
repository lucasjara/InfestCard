using System.Collections.Generic;

namespace InfestCard.Configuration;

public sealed class ApiOptions
{
    public string BaseUrl { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> CertificatePins { get; init; } = new Dictionary<string, string>();
}
