using MailKit.Security;


namespace prjBackend.Options
{
    public class SmtpOptions
    {
        public string Server { get; set; } = "";

        public int Port { get; set; }

        public string? Username { get; set; }

        public string? Password { get; set; }

        public string SenderName { get; set; } = "";

        public string SenderEmail { get; set; } = "";

        public SecureSocketOptions SocketOptions { get; set; }
            = SecureSocketOptions.None;
    }
}
