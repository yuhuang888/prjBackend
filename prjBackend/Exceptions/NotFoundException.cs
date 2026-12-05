namespace prjBackend.Exceptions
{
    // 由 AppExceptionHandler 轉成 404 Problem Details
    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message)
        {
        }
    }
}
