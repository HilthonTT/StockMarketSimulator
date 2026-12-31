using Application.Abstractions.Messaging;
using Modules.Users.Contracts.Users;

namespace Modules.Users.Application.Authentication.TwoFactor.GetTwoFactorStatus;

public sealed record GetTwoFactorStatusQuery(Guid UserId) : IQuery<TwoFactorStatusResponse>;
