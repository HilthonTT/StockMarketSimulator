using Microsoft.Extensions.Options;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Infrastructure.Authentication.Options;

namespace Modules.Users.Infrastructure.Authentication;

/// <summary>
/// The token travels in the fragment (<c>#token=</c>), which browsers never send to a server, so it can't end
/// up in access logs or Referer headers.
/// </summary>
internal sealed class PasswordResetLinkFactory(IOptions<AppOptions> options) : IPasswordResetLinkFactory
{
    public string Create(string token) =>
        $"{options.Value.PublicWebUrl.TrimEnd('/')}/reset-password#token={Uri.EscapeDataString(token)}";
}
