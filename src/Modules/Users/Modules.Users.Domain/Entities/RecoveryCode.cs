using SharedKernel;

namespace Modules.Users.Domain.Entities;

/// <summary>Replaces an authenticator code once, for when the device is lost. Deleted when used.</summary>
public sealed class RecoveryCode : Entity
{
    private RecoveryCode()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string CodeHash { get; private set; } = null!;

    public static RecoveryCode Create(Guid userId, string codeHash)
    {
        Ensure.NotNullOrEmpty(userId, nameof(userId));
        Ensure.NotNullOrEmpty(codeHash, nameof(codeHash));

        return new RecoveryCode { Id = Guid.CreateVersion7(), UserId = userId, CodeHash = codeHash };
    }
}
