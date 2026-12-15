using Microsoft.Extensions.Options;
using MimeKit;
using prjBackend.Options;
using System.Net;

namespace prjBackend.Services;

public sealed class PasswordResetEmail(SmtpServices smtp, IOptionsSnapshot<SmtpOptions> options)
{
    internal MimeMessage Build(string email, string url)
    {
        var message = new MimeMessage { Subject = "【好車行】重設您的會員密碼" };
        message.From.Add(new MailboxAddress(options.Value.SenderName, options.Value.SenderEmail));
        message.To.Add(MailboxAddress.Parse(email));

        var link = WebUtility.HtmlEncode(url);
        var minutes = PasswordResetTokens.Minutes;
        message.Body = new BodyBuilder
        {
            TextBody = $"""
                會員您好：

                我們收到您的密碼重設申請。請在 {minutes} 分鐘內開啟以下連結，設定新密碼。
                {url}

                密碼更新後，連結即失效。若您沒有提出申請，請忽略這封信，您的密碼不會變更。

                好車行會員服務中心
                """,
            HtmlBody = $"""
                <div lang="zh-Hant" style="max-width:540px;margin:auto;padding:24px;font:16px/1.7 sans-serif;color:#243449">
                  <strong>好車行｜會員服務中心</strong>
                  <h2>重設您的會員密碼</h2>
                  <p>會員您好，我們收到您的密碼重設申請。請在 <b>{minutes} 分鐘內</b>設定新密碼。</p>
                  <p><a href="{link}" style="display:inline-block;background:#125898;color:white;padding:12px 24px;border-radius:6px;text-decoration:none">重設密碼</a></p>
                  <p>若按鈕無法開啟，請複製以下網址到瀏覽器。</p>
                  <p style="word-break:break-all">{link}</p>
                  <p>密碼更新後，連結即失效。若您沒有提出申請，請忽略這封信，您的密碼不會變更。</p>
                </div>
                """
        }.ToMessageBody();
        return message;
    }

    public Task SendAsync(string email, string url, CancellationToken ct) =>
        smtp.SendAsync(Build(email, url), ct);
}
