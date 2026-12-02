using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.DataProtection;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers;

public sealed class MemberPasswordReset(
    IDataProtectionProvider protection,
    IConfiguration configuration,
    ILogger<MemberPasswordReset> logger) : BackgroundService
{
    private readonly Channel<(string Email, Uri Link)> _outbox = Channel.CreateBounded<(string, Uri)>(
        new BoundedChannelOptions(100) { SingleReader = true });
    private readonly ITimeLimitedDataProtector _protector = protection
        .CreateProtector("prjBackend.Membership.PasswordReset.v1").ToTimeLimitedDataProtector();
    private readonly IConfigurationSection _settings = configuration.GetSection("Membership:PasswordReset");

    private Uri? ResetPage =>
        Uri.TryCreate(_settings["PageUrl"], UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.Fragment.Length == 0 ? uri : null;

    public bool IsConfigured =>
        ResetPage is not null
        && !string.IsNullOrWhiteSpace(_settings["SmtpHost"])
        && MailAddress.TryCreate(_settings["From"], out _)
        && int.TryParse(_settings["SmtpPort"] ?? "587", out var port) && port is > 0 and <= 65535
        && (string.IsNullOrEmpty(_settings["SmtpUser"]) == string.IsNullOrEmpty(_settings["SmtpPassword"]));

    public void QueueEmail(User member)
    {
        var ticket = new Ticket(member.Id, member.Email, Fingerprint(member.Password!));
        var token = _protector.Protect(JsonSerializer.Serialize(ticket), TimeSpan.FromMinutes(30));
        var link = new UriBuilder(ResetPage!) { Fragment = "token=" + Uri.EscapeDataString(token) }.Uri;
        if (!_outbox.Writer.TryWrite((member.Email, link)))
            logger.LogWarning("Password reset email queue is full.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var (email, link) in _outbox.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(email, link, stoppingToken);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
            {
                logger.LogWarning("Password reset email could not be prepared ({ErrorType}).", ex.GetType().Name);
            }
        }
    }

    private async Task SendAsync(string email, Uri link, CancellationToken ct)
    {
        using var message = new MailMessage(_settings["From"]!, email)
        {
            Subject = "會員密碼重設",
            Body = $"請在 30 分鐘內開啟以下連結設定新密碼。\n\n{link.AbsoluteUri}\n\n若你沒有提出申請，可以忽略此郵件。"
        };
        using var client = new SmtpClient(_settings["SmtpHost"]!, int.Parse(_settings["SmtpPort"] ?? "587"))
        {
            EnableSsl = true
        };
        if (!string.IsNullOrEmpty(_settings["SmtpUser"]))
            client.Credentials = new NetworkCredential(_settings["SmtpUser"], _settings["SmtpPassword"]);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            await client.SendMailAsync(message, timeout.Token);
        }
        catch (SmtpException ex)
        {
            logger.LogWarning("Password reset email failed with SMTP status {Status}.", ex.StatusCode);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Password reset email delivery timed out.");
        }
    }

    public Ticket? ReadToken(string token)
    {
        try
        {
            return JsonSerializer.Deserialize<Ticket>(_protector.Unprotect(token));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or JsonException)
        {
            return null;
        }
    }

    private static string Fingerprint(string passwordHash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));

    public sealed record Ticket(int UserId, string Email, string PasswordFingerprint)
    {
        public bool Matches(User member) =>
            member.Email == Email && member.Password is not null
            && Fingerprint(member.Password) == PasswordFingerprint;
    }
}

