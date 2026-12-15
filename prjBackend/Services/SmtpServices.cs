using Microsoft.Extensions.Options;
using prjBackend.Options;
using MailKit.Net.Smtp;
using MimeKit;
using MailKit;

namespace prjBackend.Services
{
    public class SmtpServices
    {
        public readonly SmtpOptions _options;
        public SmtpServices(IOptionsMonitor<SmtpOptions> options)
        {
            _options = options.CurrentValue;
        }
        public async Task SendAsync(MimeMessage message, CancellationToken cancellationToken = default)
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(_options.Server, _options.Port, _options.SocketOptions, cancellationToken);
            if(!string.IsNullOrEmpty(_options.Username))
                await client.AuthenticateAsync(
                    _options.Username,
                    _options.Password ?? throw new InvalidOperationException("缺少 SMTP 密碼"),
                    cancellationToken
                );
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true);
        }
    }
}
