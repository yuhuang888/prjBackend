using prjBackend.Exceptions;

namespace prjBackend.Infrastructure.Storage
{
    // 圖片上傳的共用檢查（論壇、之後的賣車申請可以共用）
    // 只檢查、不存檔：呼叫端可以先把多張全部檢查完，再一起存檔
    public static class ImageValidator
    {
        private const long MaxFileSize = 5 * 1024 * 1024;   // 單檔 5 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        // 檢查通過回傳小寫的副檔名（例：".jpg"），不通過丟 BadRequestException
        public static async Task<string> ValidateAsync(IFormFile? file, CancellationToken ct)
        {
            // 少於 12 bytes 不可能是圖片
            if (file == null || file.Length < 12)
            {
                throw new BadRequestException("請選擇圖片");
            }

            if (file.Length > MaxFileSize)
            {
                throw new BadRequestException("檔案最多 5MB");
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                throw new BadRequestException("不支援的檔案格式");
            }

            // 讀出檔案開頭的 12 bytes（Magic Number)確認內容真的是圖片
            byte[] header = new byte[12];
            await using (var stream = file.OpenReadStream())
            {
                await stream.ReadExactlyAsync(header, ct);
            }

            if (!IsValidImage(header, extension))
            {
                throw new BadRequestException("檔案內容不是有效的圖片");
            }

            return extension;
        }

        // 依照副檔名比對檔案開頭的位元組，副檔名和實際內容必須是同一種格式
        private static bool IsValidImage(byte[] header, string extension)
        {
            switch (extension)
            {
                // JPG：FF D8 FF
                case ".jpg":
                case ".jpeg":
                    return header.AsSpan(0, 3).SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF });

                // PNG：89 50 4E 47 0D 0A 1A 0A（中間 50 4E 47 就是 "PNG"）
                case ".png":
                    return header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

                // WEBP：第 0～3 bytes 是 "RIFF"，第 8～11 bytes 是 "WEBP"（中間 4～7 bytes 是檔案大小，每張不同）
                case ".webp":
                    return header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                        && header.AsSpan(8, 4).SequenceEqual("WEBP"u8);

                default:
                    return false;
            }
        }
    }
}
