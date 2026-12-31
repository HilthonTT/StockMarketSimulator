using Application.Abstractions.Messaging;

namespace Modules.Users.Application.Authentication.ForgotPassword;

/// <summary>Sent by the background job; never exposed as an endpoint.</summary>
public sealed record SendPasswordResetCommand(string Email) : ICommand;
