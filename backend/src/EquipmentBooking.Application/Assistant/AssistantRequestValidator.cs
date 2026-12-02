using FluentValidation;

namespace EquipmentBooking.Application.Assistant;

public sealed class AssistantRequestValidator : AbstractValidator<AssistantRequest>
{
    public const int MaxMessages = 20;
    public const int MaxUserMessageLength = 1000;
    public const int MaxAssistantMessageLength = 4000;

    public AssistantRequestValidator()
    {
        RuleFor(request => request.Messages)
            .NotEmpty().WithMessage("Send at least one message.")
            .Must(messages => messages.Count <= MaxMessages).WithMessage($"A conversation sent to the assistant has at most {MaxMessages} messages.")
            .Must(messages => messages.Count > 0 && messages[^1].Role == AssistantRoles.User).WithMessage("The last message must be a message of the user.");

        RuleForEach(request => request.Messages).ChildRules(message =>
        {
            message.RuleFor(item => item.Role)
                .Must(role => role is AssistantRoles.User or AssistantRoles.Assistant)
                .WithMessage("'Role' must be one of: user, assistant.");
            message.RuleFor(item => item.Content)
                .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("The message must not be empty.");
            message.RuleFor(item => item.Content)
                .MaximumLength(MaxUserMessageLength).When(item => item.Role == AssistantRoles.User)
                .WithMessage($"A message has at most {MaxUserMessageLength} characters.");
            message.RuleFor(item => item.Content)
                .MaximumLength(MaxAssistantMessageLength).When(item => item.Role == AssistantRoles.Assistant)
                .WithMessage($"A reply of the assistant has at most {MaxAssistantMessageLength} characters.");
        });
    }
}
