namespace Modules.Users.Application.Abstractions.Authentication;

public interface IPasswordResetLinkFactory
{
    string Create(string token);
}
