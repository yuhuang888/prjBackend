namespace prjBackend.Data.Constants
{
    // 論壇文章分類。資料庫的 CarPosts.Category 沒有 CHECK 約束，可用的值只能靠這裡和 DTO 驗證把關
    public static class PostCategory
    {
        public const string Question = "Question";       // 詢問
        public const string Review = "Review";           // 心得
        public const string Discussion = "Discussion";   // 討論
        public const string Maintenance = "Maintenance"; // 保養

        public static readonly string[] All = { Question, Review, Discussion, Maintenance };
    }
}
