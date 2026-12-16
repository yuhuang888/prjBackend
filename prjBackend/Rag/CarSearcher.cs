using Microsoft.EntityFrameworkCore;
using prjBackend.Data;

namespace prjBackend.Rag;

// 車輛搜尋：用固定的 EF 查詢找上架中的車，條件只能從 CarSearchFilter 進來，LLM 不寫 SQL

public class CarSearcher
{
    private const int MaxResults = 3;
    private readonly AppDbContext _db;

    public CarSearcher(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CarSearchHit>> SearchAsync(CarSearchFilter filter)
    {
        // 1.只查上架中的車
        var query = _db.Cars
            .AsNoTracking()
            .Where(c => c.Status == "上架中");

        // 2. 有給條件才加上去
        if (!string.IsNullOrWhiteSpace(filter.Brand))
        {
            query = query.Where(c => c.Brand == filter.Brand);
        }

        if (filter.MinPrice != null)
        {
            query = query.Where(c => c.SellingPrice >= filter.MinPrice);
        }

        if (filter.MaxPrice != null)
        {
            query = query.Where(c => c.SellingPrice <= filter.MaxPrice);
        }

        if (!string.IsNullOrWhiteSpace(filter.Branch))
        {
            // 台 → 臺，讓「台中」也找得到「臺中」
            string branch = filter.Branch.Replace("台", "臺");
            query = query.Where(c => c.Branch != null && c.Branch.Name.Contains(branch));
        }

        // 3. 有預算上限就從最接近預算的開始排，否則新上架的優先
        if (filter.MaxPrice != null)
        {
            query = query.OrderByDescending(c => c.SellingPrice);
        }
        else
        {
            query = query.OrderByDescending(c => c.CreatedAt);
        }

        // 4. 只取需要的欄位（不取 CostPrice）
        var rows = await query
            .Take(MaxResults)
            .Select(c => new
            {
                c.Id,
                c.Brand,
                c.Model,
                c.ProductionYear,
                c.Mileage,
                c.SellingPrice,
                BranchName = c.Branch != null ? c.Branch.Name : ""
            })
            .ToListAsync();

        // 5. 轉成結果，連結指向前端車輛詳細頁
        return rows
            .Select(r => new CarSearchHit(r.Id, r.Brand, r.Model, r.ProductionYear, r.Mileage, r.SellingPrice, r.BranchName, $"/cars/{r.Id}"))
            .ToList();
    }

    // 上架中車輛有哪些品牌：之後用來檢查 LLM 抓出來的品牌是不是真的存在
    public async Task<List<string>> GetBrandsAsync()
    {
        return await _db.Cars
            .AsNoTracking()
            .Where(c => c.Status == "上架中")
            .Select(c => c.Brand)
            .Distinct()
            .OrderBy(b => b)
            .ToListAsync();
    }
}

public record CarSearchFilter(string? Brand, decimal? MinPrice, decimal? MaxPrice, string? Branch);

public record CarSearchHit(int Id, string Brand, string Model, int ProductionYear, int Mileage, decimal SellingPrice, string BranchName, string Url);