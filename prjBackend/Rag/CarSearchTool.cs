using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace prjBackend.Rag;

// 把 CarSearcher 包成 Gemini 可以呼叫的工具 search_cars
// 每個請求一個實例（Scoped），用來記住這次查到哪些車，之後整理引用來源

public class CarSearchTool
{
    private readonly CarSearcher _searcher;
    private List<string> _brands = new List<string>();

    public CarSearchTool(CarSearcher searcher)
    {
        _searcher = searcher;
    }

    // 車輛的編號從這裡開始，接在 RAG 來源後面（例如 RAG 有 3 筆，車就從 [4] 開始）
    public int StartNumber { get; set; } = 1;

    // 這次請求中工具查到的所有車，順序就是編號
    public List<CarSearchHit> Found { get; } = new List<CarSearchHit>();

    public async Task<AIFunction> CreateAsync()
    {
        // 1. 先查出目前有哪些品牌，寫進工具說明，Gemini 只能從裡面挑
        _brands = await _searcher.GetBrandsAsync();

        // 2. 把 SearchCarsAsync 包成工具：名稱、說明會傳給 Gemini
        return AIFunctionFactory.Create(
            SearchCarsAsync,
            "search_cars",
            $"查詢好車行目前上架中的車輛。使用者詢問有哪些車、推薦車、預算、品牌或某分店的車時使用。可用品牌：{string.Join("、", _brands)}");
    }

    // Gemini 決定呼叫工具時，SDK 會把它給的參數傳進來執行這個方法
    private async Task<object> SearchCarsAsync(
        [Description("品牌，只能填可用品牌中的一個；使用者沒提到就不要填")] string? brand = null,
        [Description("最低價格，單位是元，例如 50萬 填 500000；沒提到就不要填")] int? minPrice = null,
        [Description("預算上限，單位是元，例如 15萬 填 150000；沒提到就不要填")] int? maxPrice = null,
        [Description("分店名稱，例如 臺北、臺中；沒提到就不要填")] string? branch = null)
    {
        // 1. 檢查品牌：不在清單裡的直接告訴 Gemini 沒有
        string? matchedBrand = null;
        if (!string.IsNullOrWhiteSpace(brand))
        {
            matchedBrand = _brands.FirstOrDefault(b => string.Equals(b, brand.Trim(), StringComparison.OrdinalIgnoreCase));
            if (matchedBrand == null)
            {
                return new { count = 0, message = $"目前沒有 {brand} 品牌的車" };
            }
        }

        // 2. 價格是負數或 0 就當作沒填
        decimal? min = minPrice > 0 ? minPrice : null;
        decimal? max = maxPrice > 0 ? maxPrice : null;

        // 3. 用固定的查詢找車
        var hits = await _searcher.SearchAsync(new CarSearchFilter(matchedBrand, min, max, branch));

        // 4. 每台車給一個編號，記到 Found，回傳給 Gemini 的只有展示用欄位
        var cars = new List<object>();
        foreach (var h in hits)
        {
            int number = StartNumber + Found.Count;
            Found.Add(h);
            cars.Add(new
            {
                number,
                brand = h.Brand,
                model = h.Model,
                year = h.ProductionYear,
                mileageKm = h.Mileage,
                price = FormatPrice(h.SellingPrice),
                branch = h.BranchName
            });
        }

        return new { count = cars.Count, cars };
    }

    // 150000 → 15萬、1280000 → 128萬
    public static string FormatPrice(decimal price)
    {
        return $"{price / 10000m:0.##}萬";
    }
}