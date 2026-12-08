using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using prjBackend.Controllers;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Services;
using System.Threading.RateLimiting;

using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Infrastructure.ErrorHandling;
using prjBackend.Infrastructure.Storage;
using prjBackend.Services;

var builder = WebApplication.CreateBuilder(args);
//var connectionString = builder.Configuration.GetConnectionString("TeamworkConnection");

var jwtKey = builder.Configuration["Jwt:Key"];

//builder.Services.AddDbContext<AppDbContext>(options =>
//    options.UseSqlServer(connectionString));

// Add services to the container.
builder.Services.AddScoped<DbContext>(services =>
    services.GetRequiredService<AppDbContext>());

// Add services to the container.
builder.Services.AddScoped<UserServices>();

builder.Services.AddDataProtection();
builder.Services.AddSingleton<MemberPasswordReset>();
builder.Services.AddHostedService<MemberPasswordReset>(services => services.GetRequiredService<MemberPasswordReset>());

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("member-auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
});

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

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

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();