namespace prjBackend.Exceptions
{
    // 由 AppExceptionHandler 轉成 403 Problem Details
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message) : base(message)
        {
        }
    }
}
