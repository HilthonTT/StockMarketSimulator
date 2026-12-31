using Application.Abstractions.Messaging;
using Modules.Users.Contracts.Users;

namespace Modules.Users.Application.Authentication.TwoFactor.SetUpTwoFactor;

public sealed record SetUpTwoFactorCommand(Guid UserId, string Password) : ICommand<TwoFactorSetupResponse>;
