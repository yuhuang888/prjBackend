using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using System.Text;
using System.Net;                        // WebUtility.HtmlDecode
using System.Text.RegularExpressions;    // Regex
namespace prjBackend.Rag
{
    public class ForumChunker
    {
        private const int MinLength = 10;//過於短的資料排除
        private const int MaxLength = 500; // 一段最多 500 字（含前綴）
        private const int Overlap = 50; // 切開時，前後段重疊約 50 字
        private static readonly string[] Separators = { "\n", "。", "，" };
        private static readonly Dictionary<string, string> CategoryNames = new()
        {
            ["Question"] = "詢問",
            ["Review"] = "心得",
            ["Discussion"] = "討論",
            ["Maintenance"] = "保養",
        };

        private readonly AppDbContext _db;

        public ForumChunker(AppDbContext db)
        {
            _db = db;
        }

        //論壇切分的入口：讀資料 → 清理 → 組成 chunk
        public async Task<List<RagChunk>> ChunkAsync()
        {
            var posts = await LoadPostsAsync();     // 第 1 步
            var cleaned = CleanPosts(posts);        // 第 2 步

            var chunks = new List<RagChunk>();
            foreach (var post in cleaned)
            {
                chunks.AddRange(BuildChunks(post)); // 第 3 步
            }
            return chunks;
        }

        private async Task<List<ForumPost>> LoadPostsAsync()
        {
            var comments = await _db.CarPostComments
                .AsNoTracking()
                .Select(c => new ForumComment(c.Id, c.PostId, c.Content, c.ParentId, c.CreatedAt))
                .ToListAsync();

            var commentsByPost = comments.GroupBy(c => c.PostId).ToDictionary(g => g.Key, g => g.OrderBy(c => c.CreatedAt).ToList());

            var posts = await _db.CarPosts.AsNoTracking().OrderBy(p => p.CreatedAt)
                .Select(p => new
                {
                    p.Id,
                    p.Car.Brand,
                    p.Car.Model,
                    p.Title,
                    p.Content,
                    p.Category,
                    p.CreatedAt
                })
                .ToListAsync();

            return posts.Select(p => new ForumPost(
                        p.Id, 
                        p.Brand, 
                        p.Model, 
                        p.Title, 
                        p.Content, 
                        p.Category, 
                        p.CreatedAt,
                        commentsByPost.GetValueOrDefault(p.Id) ?? new List<ForumComment>()
            )).ToList();

        }


        //清理所有文章和留言
        private static List<ForumPost> CleanPosts(List<ForumPost> posts)
        {
            var result = new List<ForumPost>();

            foreach (var post in posts)
            {
                // 1. 文章 HTML 轉純文字
                string content = HtmlToText(post.Content);

                // 2. 太短的（測試文）跳過
                if (content.Length < MinLength)
                {
                    continue;
                }

                // 3. 用 with 複製一份，換掉清理過的欄位
                result.Add(post with
                {
                    Title = post.Title.Trim(),
                    Content = content,
                    Category = CategoryNames.GetValueOrDefault(post.Category, post.Category),
                    Comments = CleanComments(post.Comments)
                });
            }

            return result;
        }

        //清理一篇文章的留言@名字、去短留言、回覆掛到最上層留言
        private static List<ForumComment> CleanComments(List<ForumComment> comments)
        {
            // 1. 做成對照表：留言編號 → 留言，等一下往上找原留言用
            var byId = comments.ToDictionary(c => c.Id);
            var kept = new List<ForumComment>();

            foreach (var c in comments)
            {
                // 2. 去 @名字、整理空白
                string content = CleanCommentText(c.Content);

                // 3. 太短的跳過
                if (content.Length < MinLength)
                {
                    continue;
                }

                // 4. 往上找，直到找到最上層的留言（它的 ParentId 是 null）
                int? rootId = c.ParentId;
                while (rootId != null
                       && byId.TryGetValue(rootId.Value, out var parent)
                       && parent.ParentId != null)
                {
                    rootId = parent.ParentId;
                }

                kept.Add(c with { Content = content, ParentId = rootId });
            }

            // 5. 如果原留言被略過回覆就改成直接回覆文章
            var keptIds = kept.Select(c => c.Id).ToHashSet();
            return kept
                .Select(c => c.ParentId != null && !keptIds.Contains(c.ParentId.Value) ? c with { ParentId = null } : c)
                .ToList();
        }

        //去掉html標籤
        private static string HtmlToText(string html)
        {
            // 1. 段落、標題、清單項目、表格列、引言、圖說的結尾，還有 <br>，換成換行
            string text = Regex.Replace(html, @"<br\s*/?>|</(p|h[1-6]|li|tr|blockquote|figcaption)>", "\n", RegexOptions.IgnoreCase);

            // 2. 表格的格子之間放空格
            text = Regex.Replace(text, @"</t[dh]>", " ", RegexOptions.IgnoreCase);

            // 3. 剩下的標籤全部刪掉（包含 <img>）
            text = Regex.Replace(text, @"<[^>]+>", "");

            // 4. &amp; → &、&nbsp; → 空格
            text = WebUtility.HtmlDecode(text).Replace('\u00A0', ' ');

            // 5. 每行去頭尾空白，刪掉空行
            var lines = text.Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.Length > 0);
            return string.Join('\n', lines);
        }

        //留言刪掉 @名字，多個空白或換行縮成一個空格
        private static string CleanCommentText(string text)
        {
            text = Regex.Replace(text, @"@[^\s@]+", "");
            text = Regex.Replace(text, @"\s+", " ");
            return text.Trim();
        }

        //切chunk
        private static List<RagChunk> BuildChunks(ForumPost post)
        {
            // 1. 前綴
            string title = $"論壇・{post.Category}｜{post.Brand} {post.Model}｜{post.Title}";

            // 2. 內文 + 留言
            string body = BuildBody(post);

            // 3. 切分。前綴每段都要放，所以內文能用的長度 = 500 - 前綴長度 - 1（換行）
            var parts = SplitText(body, MaxLength - title.Length - 1);

            // 4. 每一段組成 RagChunk
            var chunks = new List<RagChunk>();
            for (int i = 0; i < parts.Count; i++)
            {
                string content = $"{title}\n{parts[i]}";
                chunks.Add(new RagChunk
                {
                    Id = $"forum:{post.Id}#{i + 1}",
                    SourceType = "forum",
                    SourceId = post.Id.ToString(),
                    Title = title,
                    Url = $"/forum/{post.Id}",
                    CarBrand = post.Brand,
                    CarModel = post.Model,
                    Content = content,
                    ContentHash = RagText.Hash(content)
                });
            }
            return chunks;
        }

        //內文 + 「留言：」+ 每則留言，回覆縮排在原留言底下
        private static string BuildBody(ForumPost post)
        {
            var sb = new StringBuilder();
            sb.Append(post.Content).Append('\n');

            if (post.Comments.Count > 0)
            {
                sb.Append("留言：\n");
                foreach (var root in post.Comments.Where(c => c.ParentId == null))
                {
                    sb.Append("- ").Append(root.Content).Append('\n');
                    foreach (var reply in post.Comments.Where(c => c.ParentId == root.Id))
                    {
                        sb.Append("  - 回覆：").Append(reply.Content).Append('\n');
                    }
                }
            }

            return sb.ToString().TrimEnd('\n');
        }

        //超過 maxLength 才切；切完再組回接近 maxLength 的段落，前後重疊約 Overlap 字
        private static List<string> SplitText(string text, int maxLength)
        {
            // 1. 不超過就不切
            if (text.Length <= maxLength)
            {
                return new List<string> { text };
            }

            // 2. 先切成小塊，每塊不超過 maxLength - Overlap（留位置給重疊）
            var pieces = SplitPieces(text, maxLength - Overlap, 0);

            // 3. 小塊依序裝進段落，裝不下就開新的一段
            var parts = new List<string>();
            var current = new List<string>();
            int currentLength = 0;

            foreach (var piece in pieces)
            {
                if (current.Count > 0 && currentLength + piece.Length > maxLength)
                {
                    // 這段滿了，存起來
                    parts.Add(string.Concat(current).Trim());

                    // 重疊：從這段的尾巴往回拿完整的小塊，總長不超過 Overlap
                    var overlap = new List<string>();
                    int overlapLength = 0;
                    for (int i = current.Count - 1; i >= 0 && overlapLength + current[i].Length <= Overlap; i--)
                    {
                        overlap.Insert(0, current[i]);
                        overlapLength += current[i].Length;
                    }
                    current = overlap;
                    currentLength = overlapLength;
                }

                current.Add(piece);
                currentLength += piece.Length;
            }

            // 4. 最後一段
            if (current.Count > 0)
            {
                parts.Add(string.Concat(current).Trim());
            }
            return parts;
        }

        //遞迴：用分隔符切，切完還太長的那塊，換下一個分隔符再切
        private static List<string> SplitPieces(string text, int maxLength, int level)
        {
            // 1. 夠短就不用再切
            if (text.Length <= maxLength)
            {
                return new List<string> { text };
            }

            // 2. 分隔符都用完了還是太長，直接每 maxLength 個字硬切
            if (level >= Separators.Length)
            {
                return text.Chunk(maxLength).Select(c => new string(c)).ToList();
            }

            // 3. 用這一層的分隔符切開，分隔符留在每塊的尾巴
            string sep = Separators[level];
            string[] parts = text.Split(sep);

            var result = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string part = i < parts.Length - 1 ? parts[i] + sep : parts[i];
                if (part.Length > 0)
                {
                    // 4. 這塊如果還太長，用下一層的分隔符再切（遞迴）
                    result.AddRange(SplitPieces(part, maxLength, level + 1));
                }
            }
            return result;
        }
    }
}
