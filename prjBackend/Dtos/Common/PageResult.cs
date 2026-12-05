namespace prjBackend.Dtos.Common
{
    // 分頁結果；前端用 TotalCount 和 PageSize 計算總頁數
    public class PageResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}
