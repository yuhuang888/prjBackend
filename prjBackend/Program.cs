using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Infrastructure.ErrorHandling;
using prjBackend.Infrastructure.Storage;
using prjBackend.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// 資料庫連線：讀 User Secrets 的 ConnectionStrings:Default
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ===== 論壇 =====
builder.Services.AddProblemDetails();                              // 錯誤統一回傳 Problem Details
builder.Services.AddExceptionHandler<AppExceptionHandler>();       // 自訂例外 → 400/403/404/409
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();   // 圖片存到 wwwroot/uploads
builder.Services.AddScoped<PostService>();
// ===== 論壇 =====

var app = builder.Build();

app.UseExceptionHandler();     // 搭配 AppExceptionHandler
app.UseStatusCodePages();      // 沒有內容的錯誤也回傳 Problem Details
app.UseStaticFiles();          // 讓 /uploads/... 的圖片可以被讀取

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "prjBackend API v1"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();