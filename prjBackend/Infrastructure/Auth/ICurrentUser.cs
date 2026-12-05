namespace prjBackend.Infrastructure.Auth
{
    // 取得目前登入的使用者。Controller 只依賴這個介面：
    // 現在用 DevCurrentUser（假登入），之後做好 JWT 登入時換成讀 JWT 的實作，Controller 與 Service 都不用改
    public interface ICurrentUser
    {
        // 沒有登入時丟 UnauthorizedException（401）
        int GetUserId();
    }
}
