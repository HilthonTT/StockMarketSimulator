using Application.Abstractions.Messaging;

namespace Modules.Users.Application.Authentication.ResetPassword;

public sealed record ResetPasswordCommand(string Token, string NewPassword) : ICommand;
