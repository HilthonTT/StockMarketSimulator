using System.Collections.Concurrent;
using Application.Abstractions.Emails;
using Contracts.Emails;

namespace Api.FunctionalTests.Abstractions;

public sealed class CapturingEmailService : IEmailService
{
    private readonly ConcurrentQueue<MailRequest> _sent = new();

    public Task SendEmailAsync(MailRequest mailRequest, bool isHtml = false, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(mailRequest);

        return Task.CompletedTask;
    }

    public int Count(string to, string subject) => _sent.Count(mail => mail.EmailTo == to && mail.Subject == subject);

    /// <summary>Emails are sent by background jobs, so they arrive a moment after the request.</summary>
    public async Task<MailRequest> WaitForAsync(string to, string subject)
    {
        for (int attempt = 0; attempt < 150; attempt++)
        {
            if (_sent.LastOrDefault(mail => mail.EmailTo == to && mail.Subject == subject) is { } mail)
            {
                return mail;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"No '{subject}' email was sent to {to}.");
    }
}
