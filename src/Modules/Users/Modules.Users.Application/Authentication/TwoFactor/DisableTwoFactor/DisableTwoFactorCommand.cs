using Application.Abstractions.Messaging;

namespace Modules.Users.Application.Authentication.TwoFactor.DisableTwoFactor;

public sealed record DisableTwoFactorCommand(Guid UserId, string Password, string Code) : ICommand;
