using System.Text.Json;
using System.Text.Json.Serialization;

namespace prjBackend.Services;

public enum CaptchaResult { Passed, Rejected, Unavailable }

public sealed class RecaptchaService(HttpClient client, IConfiguration config)
{
    private sealed record Verification(bool Success, string? Hostname,
        [property: JsonPropertyName("error-codes")] string[]? Errors);

    public async Task<CaptchaResult> VerifyAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return CaptchaResult.Rejected;

        var secret = config["Recaptcha:SecretKey"];
        var hostname = config["Recaptcha:Hostname"] ?? "localhost";
        if (string.IsNullOrWhiteSpace(secret)) return CaptchaResult.Unavailable;

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["secret"] = secret,
            ["response"] = token
        });

        try
        {
            using var response = await client.PostAsync(
                "https://www.google.com/recaptcha/api/siteverify", form, ct);
            if (!response.IsSuccessStatusCode) return CaptchaResult.Unavailable;

            var result = await response.Content.ReadFromJsonAsync<Verification>(ct);
            if (result is null || result.Errors?.Any(code =>
                code is "invalid-input-secret" or "missing-input-secret") == true)
                return CaptchaResult.Unavailable;

            return result.Success && !string.IsNullOrWhiteSpace(result.Hostname)
                && string.Equals(result.Hostname, hostname, StringComparison.OrdinalIgnoreCase)
                ? CaptchaResult.Passed : CaptchaResult.Rejected;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return CaptchaResult.Unavailable;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return CaptchaResult.Unavailable;
        }
    }
}
