using Application.Abstractions.Messaging;
using Modules.Users.Contracts.Users;

namespace Modules.Users.Application.Authentication.TwoFactor.EnableTwoFactor;

public sealed record EnableTwoFactorCommand(Guid UserId, string Code) : ICommand<RecoveryCodesResponse>;
