using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using prjBackend.Controllers;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Infrastructure.ErrorHandling;
using prjBackend.Infrastructure.Storage;
using prjBackend.Options;
using prjBackend.Services;
using System.Text;
using System.Threading.RateLimiting;
using Google.GenAI;
using Microsoft.Extensions.AI;
var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// services注入
builder.Services.AddScoped<JwtServices>();
builder.Services.AddScoped<UserJwtServices>();
builder.Services.AddHttpClient<RecaptchaService>(client => client.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddScoped<UserFvServices>();
builder.Services.AddScoped<OrderServices>();
builder.Services.AddScoped<DepositService>();
builder.Services.AddHttpClient<EcpayGateway>(client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHostedService<DepositExpiry>();

// ===== JWT =====
builder.Services.AddHttpContextAccessor();
var jwtKey = builder.Configuration["Jwt:Key"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// smtp 設定
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddTransient<SmtpServices>();
builder.Services.AddScoped<PasswordResetEmail>();
builder.Services.AddSingleton<PasswordResetTokens>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Add services to the container.
builder.Services.AddScoped<DbContext>(services =>
    services.GetRequiredService<AppDbContext>());

// Add services to the container.
builder.Services.AddScoped<UserServices>();

builder.Services.AddDataProtection();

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

// ===== 論壇 =====
builder.Services.AddProblemDetails();                              // 錯誤統一回傳 Problem Details
builder.Services.AddExceptionHandler<AppExceptionHandler>();       // 自訂例外 → 400/403/404/409
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();   // 圖片存到 wwwroot/uploads
builder.Services.AddScoped<PostService>();
// ===== 論壇 =====
// ===== RAG =====
builder.Services.AddSingleton<prjBackend.Rag.FaqChunker>();
builder.Services.AddScoped<prjBackend.Rag.BranchChunker>();
builder.Services.AddScoped<prjBackend.Rag.ForumChunker>();
builder.Services.AddSingleton<Microsoft.Extensions.AI.IEmbeddingGenerator<string, Microsoft.Extensions.AI.Embedding<float>>>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    string endpoint = config["Ollama:Endpoint"] ?? "http://localhost:11434";
    string model = config["Ollama:EmbeddingModel"] ?? "bge-m3";
    return new OllamaSharp.OllamaApiClient(new Uri(endpoint), model);
});
builder.Services.AddSingleton<prjBackend.Rag.RagEmbedder>();
builder.Services.AddDbContext<prjBackend.Rag.RagDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<prjBackend.Rag.RagIndexer>();
builder.Services.AddScoped<prjBackend.Rag.RagSearcher>();
builder.Services.AddScoped<prjBackend.Rag.CarSearcher>();
builder.Services.AddScoped<prjBackend.Rag.CarSearchTool>();
builder.Services.AddKeyedSingleton<IChatClient>("gemini", (sp, key) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    string apiKey = config["Gemini:ApiKey"] ?? throw new InvalidOperationException("缺少 Gemini:ApiKey，請放進 User Secrets");
    string model = config["Gemini:Model"] ?? "gemini-3.8-flash";
    return new Google.GenAI.Client(apiKey: apiKey)
    .AsIChatClient(model)
    .AsBuilder()
    .UseFunctionInvocation(configure: c => c.MaximumIterationsPerRequest = 3)
    .Build();
});
builder.Services.AddScoped<prjBackend.Rag.RagAnswerer>();
builder.Services.Configure<RateLimiterOptions>(options =>
{
    options.AddPolicy("assistant", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
});
// ===== RAG =====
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