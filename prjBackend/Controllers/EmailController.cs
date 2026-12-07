using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MimeKit;
using prjBackend.Options;
using prjBackend.Services;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmailController : ControllerBase
    {
        public readonly SmtpServices _smtpServices;
        public readonly SmtpOptions _smtpOptions;
        public EmailController(SmtpServices smtpServices, IOptionsMonitor<SmtpOptions> smtpOptions)
        {
            _smtpServices = smtpServices;
            _smtpOptions = smtpOptions.CurrentValue;
        }
        public SmtpOptions GetSmtpOptions()
        {
            return _smtpOptions;
        }
        public async Task SendPasswordResetAsync(
            string email,
            string resetUrl,
            CancellationToken cancellationToken = default)
        {
            var message = new MimeMessage();

            // 寄件者
            message.From.Add(new MailboxAddress(
                _smtpOptions.SenderName,
                _smtpOptions.SenderEmail
            ));

            // 收件者
            message.To.Add(MailboxAddress.Parse(email));

            // 信件標題
            message.Subject = "【好車行】密碼重設通知";

            // 信件內容
            message.Body = new TextPart("plain")
            {
                Text = $"""
                    親愛的會員您好：

                    我們收到了您的密碼重設申請。

                    請點擊以下連結重新設定您的密碼：

                    {resetUrl}

                    如果您沒有申請重設密碼，
                    請忽略此封信件。

                    【好車行】會員服務中心
                    """
            };

            await _smtpServices.SendAsync(message, cancellationToken);
        }
    }
}
