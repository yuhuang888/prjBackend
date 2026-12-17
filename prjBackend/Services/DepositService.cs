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

    public async Task<object> CreateAsync(int uid, int carId, decimal expected, bool requireSandbox)
    {
        if (requireSandbox && !gateway.Sandbox)
            throw new ConflictException("請確認後端使用 Development 環境，並關閉 Ecpay:Live。");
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

    // 首次交易使用 OrderNo。續付另存每次的 MerchantTradeNo，保留舊頁面的查單與通知。
    private async Task<List<string>> NumbersAsync(Order order, CancellationToken ct)
    {
        var numbers = new List<string>();
        if (gateway.Sandbox && await db.Database.SqlQueryRaw<int>(
            "SELECT COALESCE(OBJECT_ID(N'dbo.EcpayStageAttempts', N'U'),0) AS [Value]").SingleAsync(ct) != 0)
        {
            numbers = await db.Database.SqlQuery<string>($"""
                SELECT MerchantTradeNo AS [Value] FROM dbo.EcpayStageAttempts
                WHERE OrderId = {order.Id} AND OrderNo = {order.OrderNo} ORDER BY Id DESC
                """).ToListAsync(ct);
        }
        numbers.Add(order.OrderNo);
        return numbers;
    }

    public async Task<object?> ResumeAsync(int id, int uid, CancellationToken ct)
    {
        if (!gateway.Sandbox || !gateway.Ready) throw new ConflictException("目前未啟用綠界測試環境。");
        var order = await Payments.SingleOrDefaultAsync(o => o.Id == id && o.UserId == uid, ct);
        if (order == null) return null;
        var settled = new { id, settled = true };
        if (!Open(order) || order.PaidAt != null) return settled;

        var numbers = await NumbersAsync(order, ct);
        var expired = order.CreatedAt <= Now.AddMinutes(-15);
        bool status;
        try
        {
            status = await CheckAsync(order, numbers, ct, expired, retry: true);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "綠界續付查詢失敗 {OrderNo}", order.OrderNo);
            throw new ConflictException("目前無法連線至綠界，請稍後再試。");
        }
        if (status) return settled;
        if (expired) throw new ConflictException("已超過 15 分鐘保留期限，請查詢付款狀態。");

        // 綠界查詢不佔用資料庫鎖。取得車輛鎖後再確認訂單仍可付，避免並發續付。
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var car = await LockCar(order.CarId);
        var current = await Payments.SingleOrDefaultAsync(o => o.Id == id && o.UserId == uid, ct);
        if (current == null || !Open(current) || current.PaidAt != null) return settled;
        if (car?.Status != "付款中" || current.CarId != order.CarId || current.OrderNo != order.OrderNo ||
            current.DepositAmount != order.DepositAmount || current.CreatedAt <= Now.AddMinutes(-15))
            throw new ConflictException("車輛保留已變更，請確認訂單狀態。");

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.EcpayStageAttempts', N'U') IS NULL
            BEGIN
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource='EcpayStageAttempts.Init', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000;
                IF @result < 0 THROW 51000, 'Attempt initialization timed out', 1;
                IF OBJECT_ID(N'dbo.EcpayStageAttempts', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.EcpayStageAttempts (
                        Id int IDENTITY PRIMARY KEY, OrderId int NOT NULL, OrderNo nvarchar(50) NOT NULL,
                        MerchantTradeNo nvarchar(20) NOT NULL UNIQUE, CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                    CREATE INDEX IX_EcpayStage_Order ON dbo.EcpayStageAttempts(OrderId,OrderNo);
                END
            END
            """, ct);
        if (!(await NumbersAsync(current, ct)).SequenceEqual(numbers))
            throw new ConflictException("此訂單已開啟其他付款頁，請勿重複支付。");
        if (await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS [Value] FROM dbo.EcpayStageAttempts
            WHERE OrderId = {id} AND OrderNo = {current.OrderNo} AND CreatedAt > DATEADD(second,-5,SYSUTCDATETIME())
            """).SingleAsync(ct) > 0)
            throw new ConflictException("剛才已開啟付款頁，請稍候再試。");
        var number = "HCTR" + Guid.NewGuid().ToString("N")[..16];
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dbo.EcpayStageAttempts (OrderId, OrderNo, MerchantTradeNo)
            VALUES ({id}, {current.OrderNo}, {number})
            """, ct);
        var form = gateway.Checkout(current, number);
        await tx.CommitAsync(ct);
        return form;
    }

    public async Task<int?> ReceiveAsync(IFormCollection form, bool browser, CancellationToken ct)
    {
        if (form.Any(p => p.Value.Count != 1)) return null;
        var data = form.ToDictionary(p => p.Key, p => p.Value.ToString());
        if (!gateway.Verified(data) || data.GetValueOrDefault("SimulatePaid") != "0") return null;
        var number = data["MerchantTradeNo"];
        Order? order;
        if (gateway.Sandbox && number.StartsWith("HCTR", StringComparison.Ordinal))
        {
            var match = await db.Database.SqlQuery<int>($"""
                SELECT a.OrderId AS [Value] FROM dbo.EcpayStageAttempts a
                JOIN dbo.Orders o ON o.Id = a.OrderId AND o.OrderNo = a.OrderNo
                WHERE a.MerchantTradeNo = {number}
                """).SingleOrDefaultAsync(ct);
            order = await Payments.SingleOrDefaultAsync(o => o.Id == match, ct);
        }
        else order = await Payments.SingleOrDefaultAsync(o => o.OrderNo == number, ct);
        if (order == null || !Matches(order, number, data)) return null;
        // 瀏覽器只導回會員頁。公開的測試金鑰不能單獨作為入帳依據。
        if (browser) return order.Id;
        if (data.GetValueOrDefault("RtnCode") is not { Length: > 0 } code) return null;
        if (gateway.Sandbox) return await SyncAsync(order, ct) ? order.Id : null;
        return await ApplyAsync(order, data, code == "1") ? order.Id : null;
    }

    private static bool Matches(Order order, string number, Dictionary<string, string> data) =>
        data.GetValueOrDefault("MerchantTradeNo") == number &&
        int.TryParse(data.GetValueOrDefault("TradeAmt"), out int amount) && order.DepositAmount == amount;

    public async Task<bool> RefreshAsync(int id, int uid, CancellationToken ct)
    {
        var order = await Payments.SingleOrDefaultAsync(o => o.Id == id && o.UserId == uid, ct);
        return order != null && (order.PaidAt.HasValue || await SyncAsync(order, ct));
    }

    private async Task<bool> SyncAsync(Order order, CancellationToken ct, bool expire = false) =>
        await CheckAsync(order, await NumbersAsync(order, ct), ct, expire, retry: false);

    private async Task<bool> CheckAsync(Order order, List<string> numbers, CancellationToken ct, bool expire, bool retry)
    {
        bool unknown = false, pending = false;
        Dictionary<string, string>? failed = null;
        foreach (var number in numbers)
        {
            var data = await gateway.QueryAsync(number, ct);
            // 測試站尚無交易時回傳已簽章的 10200047，金額為 0，不能視為已付款。
            if (gateway.Sandbox && data != null && data.GetValueOrDefault("TradeStatus") == "10200047" &&
                data.GetValueOrDefault("TradeAmt") == "0" && data.GetValueOrDefault("TradeNo") == "")
            {
                pending = true;
                continue;
            }
            if (data == null || !Matches(order, number, data) || data.GetValueOrDefault("SimulatePaid") == "1")
            {
                unknown = true;
                logger.LogWarning("無法驗證綠界查單結果 {Number}", number);
                continue;
            }
            switch (data.GetValueOrDefault("TradeStatus"))
            {
                case "1":
                    if (await ApplyAsync(order, data, true)) return true;
                    unknown = true;
                    break;
                case "0": pending = true; break;
                case "10200095": failed = data; break;
                default: unknown = true; break;
            }
        }
        if (unknown)
        {
            if (retry) throw new ConflictException("暫時無法確認綠界付款狀態，請稍後再試。");
            return false;
        }
        if (retry && !expire) return false;
        if (pending && !expire) return false;
        return await ApplyAsync(order, pending ? null : failed, false, numbers);
    }

    // 所有狀態轉換先鎖同一台車，再重讀訂單，避免重複通知及逾時工作互相覆蓋。
    private async Task<bool> ApplyAsync(Order snapshot, Dictionary<string, string>? data, bool paid, List<string>? checkedNumbers = null)
    {
        var trade = data?.GetValueOrDefault("TradeNo");
        if (paid && (string.IsNullOrWhiteSpace(trade) || trade.Length > 100)) return false;
        await using var tx = await db.Database.BeginTransactionAsync();
        var car = await LockCar(snapshot.CarId);
        var order = await db.Orders.SingleAsync(o => o.Id == snapshot.Id);
        if (car == null) return false;
        if (order.PaidAt != null)
        {
            if (!paid || order.TradeNo == trade) return true;
            logger.LogCritical("訂單 {OrderNo} 出現另一筆成功交易 {TradeNo}，請人工核帳", order.OrderNo, trade);
            return false;
        }
        if (checkedNumbers != null && !(await NumbersAsync(order, CancellationToken.None)).SequenceEqual(checkedNumbers))
            return false;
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
