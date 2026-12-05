namespace prjBackend.Infrastructure.Storage
{
    // 存到 wwwroot/uploads/{yyyy}/{MM}/{guid}.ext，檔名用隨機 GUID
    public class LocalFileStorage : IFileStorage
    {
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LocalFileStorage(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct)
        {
            // 專案沒有 wwwroot 資料夾時 WebRootPath 是 null
            string webRoot = _webHostEnvironment.WebRootPath
                ?? throw new InvalidOperationException("找不到 wwwroot 資料夾，請在專案中建立 wwwroot");

            string year = DateTime.UtcNow.ToString("yyyy");
            string month = DateTime.UtcNow.ToString("MM");
            string folder = Path.Combine(webRoot, "uploads", year, month);
            Directory.CreateDirectory(folder);

            string fileName = $"{Guid.NewGuid()}{extension}";
            string fullPath = Path.Combine(folder, fileName);

            await using var fileStream = new FileStream(fullPath, FileMode.CreateNew);
            await content.CopyToAsync(fileStream, ct);

            return $"/uploads/{year}/{month}/{fileName}";
        }
    }
}
