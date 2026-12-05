namespace prjBackend.Infrastructure.Storage
{
    // 檔案儲存介面：目前存在本機 wwwroot，之後要改存雲端時只換實作
    public interface IFileStorage
    {
        // 存檔並回傳可以公開存取的網址（例：/uploads/2026/12/xxx.jpg）
        Task<string> SaveAsync(Stream content, string extension, CancellationToken ct);
    }
}
