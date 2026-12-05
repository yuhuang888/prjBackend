using AngleSharp.Html.Parser;
using Ganss.Xss;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.Common;
using prjBackend.Dtos.Post;
using prjBackend.Exceptions;
using prjBackend.Infrastructure.Storage;

namespace prjBackend.Services
{
    // 論壇：文章、留言、圖片上傳
    // 和 CarShop 版本的差異：
    // 1. CarPosts.CarId 必填 → 文章一定有關聯車輛，車輛不存在時回 400（不能改成 null）
    // 2. 資料庫的 CreatedAt 預設值是 getdate()（本地時間）→ 寫入時一律自己給 DateTime.UtcNow，輸出時標成 UTC
    // 3. 回覆和上一層留言之間沒有外鍵 → 回覆時一定要檢查上一層留言存在；刪留言時要自己刪回覆
    // 4. 目前沒有登入機制 → 會員 Id 由前端帶入；新增時檢查會員存在，編輯／刪除時檢查是不是本人
    public class PostService
    {
        private const int DefaultPageSize = 20;
        private const int MaxPageSize = 50;

        private readonly AppDbContext _db;
        private readonly IFileStorage _fileStorage;

        public PostService(AppDbContext db, IFileStorage fileStorage)
        {
            _db = db;
            _fileStorage = fileStorage;
        }

        // ============================== 文章 ==============================

        public async Task<int> CreatePostAsync(CreatePostRequest request)
        {
            await EnsureUserExistsAsync(request.UserId);
            await EnsureCarExistsAsync(request.CarId);
            string content = SanitizeOrThrow(request.Content);

            var post = new CarPost
            {
                CarId = request.CarId,
                UserId = request.UserId,
                Title = request.Title.Trim(),
                Content = content,
                Category = request.Category,
                CreatedAt = DateTime.UtcNow,
            };

            _db.CarPosts.Add(post);
            await _db.SaveChangesAsync();

            return post.Id;
        }

        public async Task<PostDetail> GetPostDetailAsync(int postId)
        {
            var post = await _db.CarPosts.AsNoTracking()
                .Where(p => p.Id == postId)
                .Select(p => new PostDetail
                {
                    Id = p.Id,
                    Title = p.Title,
                    Content = p.Content,
                    Category = p.Category,
                    CreatedAt = DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc),
                    AuthorId = p.UserId,
                    AuthorName = p.User.Name,
                    CarId = p.CarId,
                    CarName = p.Car.Brand + " " + p.Car.Model,
                    // 主圖優先，沒有主圖拿 Id 最小的
                    CarImageUrl = p.Car.CarImages
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.Id)
                        .Select(i => i.ImageUrl)
                        .FirstOrDefault(),
                    CarPrice = p.Car.SellingPrice,
                    CarStatus = p.Car.Status,
                })
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("找不到這篇文章");

            // 留言平的查出來（舊到新），在記憶體依 ParentId 分成兩層
            var comments = await _db.CarPostComments.AsNoTracking()
                .Where(c => c.PostId == postId)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Select(c => new CommentItem
                {
                    Id = c.Id,
                    ParentId = c.ParentId,
                    Content = c.Content,
                    CreatedAt = DateTime.SpecifyKind(c.CreatedAt, DateTimeKind.Utc),
                    AuthorId = c.UserId,
                    AuthorName = c.User.Name,
                })
                .ToListAsync();

            var topLevel = comments.Where(c => c.ParentId == null).ToList();
            foreach (var comment in topLevel)
            {
                comment.Replies = comments.Where(r => r.ParentId == comment.Id).ToList();
            }
            post.Comments = topLevel;

            return post;
        }

        public async Task<PageResult<PostListItem>> GetPostsAsync(PostQuery query)
        {
            int page = NormalizePage(query.Page);
            int pageSize = NormalizePageSize(query.PageSize);

            var posts = _db.CarPosts.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.Keyword))
            {
                string keyword = query.Keyword.Trim();
                // 車名是「品牌 車型」：輸入 Toyota、Altis、Toyota Altis 都找得到
                posts = posts.Where(p => p.Title.Contains(keyword)
                    || (p.Car.Brand + " " + p.Car.Model).Contains(keyword));
            }

            if (query.CarId != null)
            {
                posts = posts.Where(p => p.CarId == query.CarId);
            }

            if (!string.IsNullOrWhiteSpace(query.Category))
            {
                posts = posts.Where(p => p.Category == query.Category);
            }

            if (!string.IsNullOrWhiteSpace(query.Brand))
            {
                string brand = query.Brand.Trim();
                posts = posts.Where(p => p.Car.Brand == brand);
            }

            int totalCount = await posts.CountAsync();

            IOrderedQueryable<CarPost> ordered = query.Sort switch
            {
                // 留言最多；一樣多時新的在前，最後用 Id 讓換頁順序固定
                "comments" => posts.OrderByDescending(p => p.CarPostComments.Count())
                    .ThenByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id),
                // newest 或沒填：最新發表
                _ => posts.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
            };

            var items = await ToListItems(ordered.Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync();

            return new PageResult<PostListItem> { Items = items, Page = page, PageSize = pageSize, TotalCount = totalCount };
        }

        // 某位會員的文章（會員中心「我的文章」）
        public async Task<PageResult<PostListItem>> GetUserPostsAsync(int userId, int page, int pageSize)
        {
            page = NormalizePage(page);
            pageSize = NormalizePageSize(pageSize);

            var posts = _db.CarPosts.AsNoTracking().Where(p => p.UserId == userId);
            int totalCount = await posts.CountAsync();

            var items = await ToListItems(posts
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize))
                .ToListAsync();

            return new PageResult<PostListItem> { Items = items, Page = page, PageSize = pageSize, TotalCount = totalCount };
        }

        // 論壇「品牌」篩選的選項：有文章關聯到的車輛品牌（已售出的車也算）
        public async Task<List<string>> GetBrandsAsync()
        {
            return await _db.CarPosts.AsNoTracking()
                .Select(p => p.Car.Brand)
                .Distinct()
                .OrderBy(b => b)
                .ToListAsync();
        }

        public async Task UpdatePostAsync(int postId, CreatePostRequest request)
        {
            var post = await _db.CarPosts.FirstOrDefaultAsync(p => p.Id == postId)
                ?? throw new NotFoundException("找不到這篇文章");

            if (post.UserId != request.UserId)
            {
                throw new ForbiddenException("只有作者可以編輯文章");
            }

            await EnsureCarExistsAsync(request.CarId);
            string content = SanitizeOrThrow(request.Content);

            post.CarId = request.CarId;
            post.Title = request.Title.Trim();
            post.Content = content;
            post.Category = request.Category;

            await _db.SaveChangesAsync();
        }

        public async Task DeletePostAsync(int postId, int userId)
        {
            var post = await _db.CarPosts.FirstOrDefaultAsync(p => p.Id == postId)
                ?? throw new NotFoundException("找不到這篇文章");

            if (post.UserId != userId)
            {
                throw new ForbiddenException("只有作者可以刪除文章");
            }

            // 資料庫的 FK_CarPostComments_CarPosts 是串聯刪除，但仍明確刪除留言：
            // 不依賴資料庫設定，而且同一次 SaveChangesAsync 完成
            var comments = await _db.CarPostComments.Where(c => c.PostId == postId).ToListAsync();
            _db.CarPostComments.RemoveRange(comments);
            _db.CarPosts.Remove(post);
            await _db.SaveChangesAsync();
        }

        // ============================== 留言 ==============================

        public async Task<int> CreateCommentAsync(int postId, CreateCommentRequest request)
        {
            await EnsureUserExistsAsync(request.UserId);

            if (!await _db.CarPosts.AnyAsync(p => p.Id == postId))
            {
                throw new NotFoundException("找不到這篇文章");
            }

            int? parentId = request.ParentId;
            if (parentId != null)
            {
                // ParentId 沒有外鍵，資料庫不會擋不存在的 Id，所以一定要在這裡檢查
                var parent = await _db.CarPostComments.AsNoTracking()
                    .Where(c => c.Id == parentId && c.PostId == postId)
                    .Select(c => new { c.Id, c.ParentId })
                    .FirstOrDefaultAsync()
                    ?? throw new BadRequestException("回覆的留言不存在");

                // 只有兩層：回覆「回覆」時，ParentId 存成第一層留言
                parentId = parent.ParentId ?? parent.Id;
            }

            var comment = new CarPostComment
            {
                PostId = postId,
                UserId = request.UserId,
                Content = request.Content.Trim(),
                ParentId = parentId,
                CreatedAt = DateTime.UtcNow,
            };

            _db.CarPostComments.Add(comment);
            await _db.SaveChangesAsync();

            return comment.Id;
        }

        public async Task UpdateCommentAsync(int postId, int commentId, UpdateCommentRequest request)
        {
            var comment = await _db.CarPostComments.FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId)
                ?? throw new NotFoundException("找不到這則留言");

            if (comment.UserId != request.UserId)
            {
                throw new ForbiddenException("只有留言者可以編輯留言");
            }

            comment.Content = request.Content.Trim();
            await _db.SaveChangesAsync();
        }

        public async Task DeleteCommentAsync(int postId, int commentId, int userId)
        {
            var comment = await _db.CarPostComments.FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId)
                ?? throw new NotFoundException("找不到這則留言");

            if (comment.UserId != userId)
            {
                throw new ForbiddenException("只有留言者可以刪除留言");
            }

            // 回覆和上一層留言之間沒有外鍵，資料庫不會串聯刪除 → 自己刪掉它的回覆
            var replies = await _db.CarPostComments.Where(c => c.ParentId == commentId).ToListAsync();
            _db.CarPostComments.RemoveRange(replies);
            _db.CarPostComments.Remove(comment);
            await _db.SaveChangesAsync();
        }

        // ============================== 圖片 ==============================

        // CKEditor 插入照片：檢查通過後存檔並回傳網址；檢查失敗丟 BadRequestException
        public async Task<string> UploadImageAsync(IFormFile? file, CancellationToken ct)
        {
            string extension = await ImageValidator.ValidateAsync(file, ct);

            // 檢查時已經讀過檔案開頭，重新開一次才能從頭存檔；通過檢查代表 file 不是 null
            await using var stream = file!.OpenReadStream();
            return await _fileStorage.SaveAsync(stream, extension, ct);
        }

        // ============================== private ==============================

        // 會員 Id 是前端帶入的，不存在時寫入會違反外鍵（500）→ 先檢查，回 400
        private async Task EnsureUserExistsAsync(int userId)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == userId))
            {
                throw new BadRequestException("會員不存在");
            }
        }

        private async Task EnsureCarExistsAsync(int carId)
        {
            if (!await _db.Cars.AnyAsync(c => c.Id == carId))
            {
                throw new BadRequestException("關聯的車輛不存在");
            }
        }

        // 列表、我的文章共用的投影
        private static IQueryable<PostListItem> ToListItems(IQueryable<CarPost> posts)
        {
            return posts.Select(p => new PostListItem
            {
                Id = p.Id,
                Title = p.Title,
                Category = p.Category,
                CreatedAt = DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc),
                AuthorName = p.User.Name,
                CarId = p.CarId,
                CarName = p.Car.Brand + " " + p.Car.Model,
                CommentCount = p.CarPostComments.Count(),
            });
        }

        private static int NormalizePage(int page) => page < 1 ? 1 : page;

        private static int NormalizePageSize(int pageSize) =>
            pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        // 過濾 CKEditor 送來的 HTML（防 XSS）；<img> 只允許本站 /uploads/ 的圖片
        // 過濾後沒有文字也沒有圖片 → 400
        private static string SanitizeOrThrow(string html)
        {
            var sanitizer = new HtmlSanitizer();
            sanitizer.FilterUrl += (_, e) =>
            {
                if (e.Tag.TagName == "IMG" && !e.OriginalUrl.StartsWith("/uploads/"))
                {
                    e.SanitizedUrl = null;
                }
            };
            string clean = sanitizer.Sanitize(html);

            var doc = new HtmlParser().ParseDocument(clean);
            bool hasText = !string.IsNullOrWhiteSpace(doc.Body?.TextContent);
            bool hasImage = doc.QuerySelector("img[src]") != null;

            if (!hasText && !hasImage)
            {
                throw new BadRequestException("文章內容不可為空");
            }

            return clean;
        }
    }
}
