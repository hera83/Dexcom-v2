using System.Net;

namespace api.Services.Dexcom;

public class DexcomException(
    HttpStatusCode statusCode,
    DexcomErrorKind errorKind,
    string message,
    HttpStatusCode? upstreamStatusCode = null,
    string? dexcomCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Hvad der gik galt, så en kalder kan reagere uden at læse beskeden.</summary>
    public DexcomErrorKind ErrorKind { get; } = errorKind;

    /// <summary>Statuskoden fra Dexcom, eller null hvis Dexcom ikke blev kaldt eller ikke kunne nås.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;

    /// <summary>Dexcoms fejlkode (feltet Code), fx SessionIdNotFound, eller null.</summary>
    public string? DexcomCode { get; } = dexcomCode;
}
