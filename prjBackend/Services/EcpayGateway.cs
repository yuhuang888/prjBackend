using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using prjBackend.Data.Entities;

namespace prjBackend.Services;

public sealed class EcpayGateway(HttpClient client, IConfiguration config, IWebHostEnvironment env)
{
    private const string TestKey = "pwFHCqoQZGmho4w6";
    private const string TestIv = "EkRm7iFT261dpevs";
    private readonly bool sandbox = env.IsDevelopment() && !config.GetValue<bool>("Ecpay:Live");
    private string Merchant => sandbox ? "3002607" : config["Ecpay:MerchantId"] ?? "";
    private string Key => sandbox ? TestKey : config["Ecpay:HashKey"] ?? "";
    private string Iv => sandbox ? TestIv : config["Ecpay:HashIV"] ?? "";
    private string Api => (config["Ecpay:BackendUrl"] ?? (sandbox ? "https://localhost:7075" : "")).TrimEnd('/');
    private string Site => (config["Ecpay:FrontendUrl"] ?? (sandbox ? "http://localhost:5173" : "")).TrimEnd('/');
    private string Host => sandbox ? "https://payment-stage.ecpay.com.tw" : "https://payment.ecpay.com.tw";
    public bool Sandbox => sandbox;
    public string Prefix => sandbox ? "HCT" : "HCP";
    public string ResultUrl(int id) => $"{Site}/payment/result?orderId={id}";

    public bool Ready
    {
        get
        {
            bool Valid(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && uri.GetLeftPart(UriPartial.Authority) == value && value.Length <= 140
                && (uri.Scheme == "https" || (sandbox && uri.IsLoopback && uri.Scheme == "http"))
                && (sandbox || !uri.IsLoopback);
            return Valid(Api) && Valid(Site) && (sandbox ||
                (config.GetValue<bool>("Ecpay:Live") && Merchant.Length > 0 && Merchant != "3002607"
                 && Key.Length == 16 && Iv.Length == 16 && Key != TestKey && Iv != TestIv));
        }
    }

    // 全方位金流 V5 要先編碼整串，再轉小寫。
    public string Sign(IDictionary<string, string> fields)
    {
        var data = string.Join("&", fields.Where(x => x.Key != "CheckMacValue")
            .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Select(x => $"{x.Key}={x.Value}"));
        var encoded = HttpUtility.UrlEncode($"HashKey={Key}&{data}&HashIV={Iv}").ToLowerInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(encoded)));
    }

    public bool Verified(Dictionary<string, string> data) =>
        Ready && data.GetValueOrDefault("MerchantID") == Merchant &&
        data.GetValueOrDefault("MerchantTradeNo")?.StartsWith(Prefix, StringComparison.Ordinal) == true &&
        data.TryGetValue("CheckMacValue", out var mac) &&
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(mac), Encoding.ASCII.GetBytes(Sign(data)));

    public object Checkout(Order order, string? attempt = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["MerchantID"] = Merchant,
            ["MerchantTradeNo"] = attempt ?? order.OrderNo,
            ["MerchantTradeDate"] = (attempt == null ? order.CreatedAt : DateTime.UtcNow.AddHours(8)).ToString("yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture),
            ["PaymentType"] = "aio",
            ["TotalAmount"] = order.DepositAmount.ToString("0", CultureInfo.InvariantCulture),
            ["TradeDesc"] = "CarDeposit",
            ["ItemName"] = "中古車購車訂金",
            ["ChoosePayment"] = "Credit",
            ["EncryptType"] = "1",
            ["ReturnURL"] = Api + "/api/orders/ecpay/notify",
            ["OrderResultURL"] = Api + "/api/orders/ecpay/return",
            ["ClientBackURL"] = ResultUrl(order.Id)
        };
        fields["CheckMacValue"] = Sign(fields);
        return new { order.Id, order.DepositAmount, sandbox, action = Host + "/Cashier/AioCheckOut/V5", fields };
    }

    public async Task<Dictionary<string, string>?> QueryAsync(string number, CancellationToken ct)
    {
        if (!Ready || !number.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var fields = new Dictionary<string, string>
        {
            ["MerchantID"] = Merchant, ["MerchantTradeNo"] = number,
            ["TimeStamp"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
        };
        fields["CheckMacValue"] = Sign(fields);
        using var response = await client.PostAsync(Host + "/Cashier/QueryTradeInfo/V5",
            new FormUrlEncodedContent(fields), ct);
        response.EnsureSuccessStatusCode();
        var parsed = HttpUtility.ParseQueryString(await response.Content.ReadAsStringAsync(ct));
        var data = new Dictionary<string, string>();
        foreach (var key in parsed.AllKeys)
        {
            if (key == null || parsed.GetValues(key)?.Length != 1) return null;
            data.Add(key, parsed[key]!);
        }
        return Verified(data) && data["MerchantTradeNo"] == number ? data : null;
    }
}
