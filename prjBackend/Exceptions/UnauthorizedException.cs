namespace prjBackend.Exceptions
{
    // 由 AppExceptionHandler 轉成 401 Problem Details
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException(string message) : base(message)
        {
        }
    }
}
