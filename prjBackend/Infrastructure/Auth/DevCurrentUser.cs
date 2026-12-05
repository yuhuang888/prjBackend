using prjBackend.Exceptions;

namespace prjBackend.Infrastructure.Auth
{
    // 開發用的假登入（只在 Development 環境註冊，見 Program.cs）
    // 1. 請求帶有標頭 X-Dev-User-Id：用這個 Id（方便切換不同使用者測試「本人才能編輯」）
    // 2. 沒帶標頭：用 appsettings.Development.json 的 DevAuth:UserId
    // 3. 都沒有：視為未登入 → 401
    // Id 必須是 Users 資料表裡存在的會員，否則寫入時會違反外鍵
    public class DevCurrentUser : ICurrentUser
    {
        public const string HeaderName = "X-Dev-User-Id";

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public DevCurrentUser(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        public int GetUserId()
        {
            string? header = _httpContextAccessor.HttpContext?.Request.Headers[HeaderName].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                if (int.TryParse(header, out int headerId) && headerId > 0)
                {
                    return headerId;
                }
                throw new UnauthorizedException($"{HeaderName} 格式不正確");
            }

            int configId = _configuration.GetValue<int>("DevAuth:UserId");
            if (configId > 0)
            {
                return configId;
            }

            throw new UnauthorizedException("請先登入");
        }
    }
}
