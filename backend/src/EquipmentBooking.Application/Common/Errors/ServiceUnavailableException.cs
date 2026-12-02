namespace EquipmentBooking.Application.Common.Errors;

/// <summary>An external service that the operation needs, such as the language model, cannot answer now.</summary>
public sealed class ServiceUnavailableException : AppException
{
    public ServiceUnavailableException(string code, string message)
        : base(code, message)
    {
    }
}
