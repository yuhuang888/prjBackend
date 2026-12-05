namespace prjBackend.Exceptions
{
    // 由 AppExceptionHandler 轉成 400 Problem Details
    public class BadRequestException : Exception
    {
        public BadRequestException(string message) : base(message)
        {
        }
    }
}
