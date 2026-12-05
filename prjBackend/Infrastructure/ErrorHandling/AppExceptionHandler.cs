using Microsoft.AspNetCore.Diagnostics;
using prjBackend.Exceptions;

namespace prjBackend.Infrastructure.ErrorHandling
{
    // Service 丟出的自訂例外 → 對應的 HTTP 狀態碼與 Problem Details；Controller 不寫 try/catch
    public class AppExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService _problemDetailsService;

        public AppExceptionHandler(IProblemDetailsService problemDetailsService)
        {
            _problemDetailsService = problemDetailsService;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            int? statusCode = exception switch
            {
                BadRequestException => 400,
                UnauthorizedException => 401,
                ForbiddenException => 403,
                NotFoundException => 404,
                ConflictException => 409,
                _ => null
            };

            // 其他例外交給預設處理（500）
            if (statusCode == null)
            {
                return false;
            }

            httpContext.Response.StatusCode = statusCode.Value;

            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = { Status = statusCode, Title = exception.Message }
            });
        }
    }
}
