namespace prjBackend.Exceptions
{
    // 由 AppExceptionHandler 轉成 409 Problem Details
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message)
        {
        }
    }
}
