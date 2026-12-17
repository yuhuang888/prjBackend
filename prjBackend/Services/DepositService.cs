using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Exceptions;

namespace prjBackend.Services;

public sealed class DepositService(AppDbContext db, EcpayGateway gateway, ILogger<DepositService> logger)
{
    public const string Method = "綠界信用卡";
    private static DateTime Now => DateTime.UtcNow.AddHours(8);
    private static bool Open(Order o) => o.PaymentStatus == "未付款";
    private Task<Car?> LockCar(int id) => db.Cars
        .FromSqlInterpolated($"SELECT * FROM [Cars] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
        .SingleOrDefaultAsync();

    public async Task<object> CreateAsync(int uid, int carId, decimal expected)
    {
        if (!gateway.Ready) throw new ConflictException("金流尚未設定完成，請聯絡店家。");
        await using var tx = await db.Database.BeginTransactionAsync();
        var car = await LockCar(carId);
        if (car == null || car.Status != "上架中")
            throw new ConflictException("車輛目前無法付訂，請至我的訂單確認是否已有訂單。");
        var amount = decimal.Round(car.SellingPrice * 0.05m, 0, MidpointRounding.AwayFromZero);
        if (amount < 1 || expected != amount)
            throw new ConflictException("訂金金額已變動，請重新整理車輛頁面。");
        if (await db.Orders.AnyAsync(o => o.CarId == carId && o.PaymentMethod == Method &&
                (o.PaymentStatus == "未付款" || o.PaymentStatus == "已付款")))
            throw new ConflictException("此車已有訂單，請聯絡店家。");

        var order = new Order
        {
            UserId = uid, CarId = carId, CreatedAt = Now,
            OrderNo = gateway.Prefix + Guid.NewGuid().ToString("N")[..17],
            DepositAmount = amount, PaymentMethod = Method, PaymentStatus = "未付款"
        };
        db.Orders.Add(order);
        car.Status = "付款中";
        await db.SaveChangesAsync();
        var form = gateway.Checkout(order);
        await tx.CommitAsync();
        return form;
    }

    private IQueryable<Order> Payments => db.Orders.AsNoTracking()
        .Where(o => o.PaymentMethod == Method && o.OrderNo.StartsWith(gateway.Prefix));

    public async Task<int?> ReceiveAsync(IFormCollection form, bool browser, CancellationToken ct)
    {
        if (form.Any(p => p.Value.Count != 1)) return null;
        var data = form.ToDictionary(p => p.Key, p => p.Value.ToString());
        if (!gateway.Verified(data) || data.GetValueOrDefault("SimulatePaid") != "0") return null;
        var number = data["MerchantTradeNo"];
        var order = await Payments.SingleOrDefaultAsync(o => o.OrderNo == number, ct);
        if (order == null || !Matches(order, data)) return null;
        // 瀏覽器只導回會員頁。公開的測試金鑰不能單獨作為入帳依據。
        if (browser) return order.Id;
        if (data.GetValueOrDefault("RtnCode") is not { Length: > 0 } code) return null;
        if (gateway.Sandbox) return await SyncAsync(order, ct) ? order.Id : null;
        return await ApplyAsync(order, data, code == "1") ? order.Id : null;
    }

    private static bool Matches(Order order, Dictionary<string, string> data) =>
        data.GetValueOrDefault("MerchantTradeNo") == order.OrderNo &&
        int.TryParse(data.GetValueOrDefault("TradeAmt"), out int amount) && order.DepositAmount == amount;

    public async Task<bool> RefreshAsync(int id, int uid, CancellationToken ct)
    {
        var order = await Payments.SingleOrDefaultAsync(o => o.Id == id && o.UserId == uid, ct);
        return order != null && (order.PaidAt.HasValue || await SyncAsync(order, ct));
    }

    private async Task<bool> SyncAsync(Order order, CancellationToken ct, bool expire = false)
    {
        var data = await gateway.QueryAsync(order.OrderNo, ct);
        if (data == null || !Matches(order, data) || data.GetValueOrDefault("SimulatePaid") == "1")
        {
            logger.LogWarning("無法驗證綠界查單結果，保留訂單 {OrderNo} 原狀", order.OrderNo);
            return false;
        }
        return data.GetValueOrDefault("TradeStatus") switch
        {
            "1" => await ApplyAsync(order, data, true),
            "0" when expire => await ApplyAsync(order, null, false),
            "10200095" => await ApplyAsync(order, data, false),
            _ => false
        };
    }

    // 所有狀態轉換先鎖同一台車，再重讀訂單，避免重複通知及逾時工作互相覆蓋。
    private async Task<bool> ApplyAsync(Order snapshot, Dictionary<string, string>? data, bool paid)
    {
        var trade = data?.GetValueOrDefault("TradeNo");
        if (paid && (string.IsNullOrWhiteSpace(trade) || trade.Length > 100)) return false;
        await using var tx = await db.Database.BeginTransactionAsync();
        var car = await LockCar(snapshot.CarId);
        var order = await db.Orders.SingleAsync(o => o.Id == snapshot.Id);
        if (car == null) return false;
        if (order.PaidAt != null) return !paid || order.TradeNo == trade;
        bool holdsCar = Open(order) && car.Status == "付款中";
        if (paid)
        {
            order.TradeNo = trade;
            order.PaidAt = DateTime.TryParseExact(data!.GetValueOrDefault("PaymentDate"), "yyyy/MM/dd HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None,
                out var date) ? date : Now;
            order.PaymentStatus = holdsCar ? "已付款" : "已收款待人工確認";
            if (holdsCar) car.Status = "已保留";
            else logger.LogCritical("訂單 {OrderNo} 於保留失效後收到款項，請人工確認或退款", order.OrderNo);
        }
        else if (Open(order))
        {
            order.PaymentStatus = data == null ? "已逾期" : "付款失敗";
            if (holdsCar) car.Status = "上架中";
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task ExpireAsync(CancellationToken ct)
    {
        var cutoff = Now.AddMinutes(-15);
        var expired = await Payments.Where(o => o.PaymentStatus == "未付款" && o.CreatedAt <= cutoff)
            .OrderBy(o => o.CreatedAt).Take(50).ToListAsync(ct);
        foreach (var order in expired)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await SyncAsync(order, ct, expire: true);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogError(e, "逾時查單失敗 {OrderNo}", order.OrderNo);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }
}

public sealed class DepositExpiry(IServiceScopeFactory scopes, ILogger<DepositExpiry> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                using var scope = scopes.CreateScope();
                if (scope.ServiceProvider.GetRequiredService<EcpayGateway>().Ready)
                    await scope.ServiceProvider.GetRequiredService<DepositService>().ExpireAsync(ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogError(e, "訂單逾時檢查失敗，下一輪重試");
            }
        }
    }
}
