using Microsoft.EntityFrameworkCore;
using prjBackend.Data;

namespace prjBackend.Rag;

// 分店切分：一間分店就是一段

public class BranchChunker
{
    private readonly AppDbContext _db;

    public BranchChunker(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<RagChunk>> ChunkAsync()
    {
        
        var branches = await _db.Branches
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .Select(b => new { b.Id, b.Name, b.Address, b.Phone, b.Detail, b.GoogleMap })
            .ToListAsync();

        var chunks = new List<RagChunk>();

        foreach (var b in branches)
        {
            // 第 2 步：組成文字
            string title = $"分店｜{b.Name}";

            var lines = new List<string>
            {
                title,
                $"地址：{b.Address}",
                $"電話：{b.Phone}"
            };
            if (!string.IsNullOrWhiteSpace(b.Detail))   // Detail 有資料才加
            {
                lines.Add(b.Detail.Trim());
            }

            string content = string.Join("\n", lines);

            // 第 3 步：做成一段
            chunks.Add(new RagChunk
            {
                Id = $"branch:{b.Id}",
                SourceType = "branch",
                SourceId = b.Id.ToString(),
                Title = title,
                Url = b.GoogleMap?.Replace("&output=embed", ""),  // 嵌入用網址 → 一般地圖網址
                Content = content,
                ContentHash = RagText.Hash(content)
            });
        }

        return chunks;
    }
}