namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>An error that an operation can return, shown in the API specification with an example.</summary>
/// <param name="Status">HTTP status code.</param>
/// <param name="Code">Stable error code in the "code" field of the problem details.</param>
/// <param name="Title">Title of the problem details for this kind of error.</param>
/// <param name="Detail">Message in the "detail" field, as the API returns it; none for errors raised by the framework.</param>
/// <param name="Extensions">Additional fields of the problem details, for example the conflicting periods.</param>
internal sealed record DocumentedError(int Status, string Code, string Title, string? Detail, IReadOnlyDictionary<string, object?>? Extensions = null);
