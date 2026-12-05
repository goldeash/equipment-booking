namespace EquipmentBooking.Application.Assistant;

/// <summary>Problem found in a drafted answer, with the instruction given to the model to correct it.</summary>
/// <param name="Kind">One of the values of AnswerIssueKinds.</param>
/// <param name="InventoryNumber">Inventory number the problem is about, in upper case.</param>
/// <param name="Instruction">Correction sent to the model.</param>
/// <param name="WrongName">Name written by the model, for a wrong name.</param>
/// <param name="CorrectName">Name of the item in the database, for a wrong name or a wrong date.</param>
/// <param name="ItemId">Identifier of the item, for a wrong date.</param>
public sealed record AnswerIssue(string Kind, string InventoryNumber, string Instruction, string? WrongName = null, string? CorrectName = null, long? ItemId = null);
