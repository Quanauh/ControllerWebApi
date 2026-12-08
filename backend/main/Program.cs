using Microsoft.AspNetCore.Diagnostics;
using Oracle.ManagedDataAccess.Client;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using Serilog.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi;
using HuanBank.Api.Services;
using HuanBank.Api.DAO;
using HuanBank.Api.Validators;
using HuanBank.Api.Util;
using HuanBank.Api.Authorization;
using System.Security.Claims;
var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    var envFile = Path.Combine(builder.Environment.ContentRootPath, ".env");
    if (File.Exists(envFile))
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(envFile))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;

            var separator = trimmed.IndexOf('=');
            if (separator <= 0)
                throw new InvalidOperationException("Invalid .env line: expected KEY=VALUE.");

            var name = trimmed[..separator].Trim();
            if (name != "Jwt__Key" && name != "ConnectionStrings__Oracle")
                throw new InvalidOperationException("Unsupported .env key: " + name);

            values[name.Replace("__", ":", StringComparison.Ordinal)] = trimmed[(separator + 1)..].Trim();
        }

        builder.Configuration.AddInMemoryCollection(values);
        builder.Configuration.AddEnvironmentVariables();
    }
}
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key must be configured with at least 32 UTF-8 bytes.");

var database = new Database(builder.Configuration);

// Add services to the container.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .WriteTo.File(
        path: "logs/log_.txt",
        rollingInterval: RollingInterval.Day
    )
    .CreateLogger();
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<IAccountDAO,AccountDAO>();
builder.Services.AddSingleton(database);
builder.Services.AddScoped<IBankService,BankService>();
builder.Services.AddScoped<IRegisterAccountValidator, RegisterAccountValidator>();
builder.Services.AddScoped<IMoneyTransactionValidator, MoneyTransactionValidator>();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Nhap: Bearer {token}",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
builder.Services.AddScoped<TokenService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, PermissionResultHandler>();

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
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate = "Bearer";
                var message = context.AuthenticateFailure switch
                {
                    SecurityTokenExpiredException => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                    { Message: "Account is inactive or has no assigned roles." } => "Tài khoản không hoạt động hoặc chưa được gán vai trò.",
                    null => "Bạn cần đăng nhập để sử dụng chức năng này.",
                    _ => "Thông tin xác thực không hợp lệ. Vui lòng đăng nhập lại."
                };
                await context.Response.WriteAsJsonAsync(new { message });
            },
            OnTokenValidated = context =>
            {
                var accountNumber = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(accountNumber) ||
                    context.HttpContext.RequestServices.GetRequiredService<IAccountDAO>()
                        .GetActiveRoles(accountNumber).Count == 0)
                    context.Fail("Account is inactive or has no assigned roles.");

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in new[]
    {
        BankPermissions.ViewAccount,
        BankPermissions.ViewBalance,
        BankPermissions.ViewHistory,
        BankPermissions.Deposit,
        BankPermissions.Withdraw,
        BankPermissions.Transfer
    })
    {
        options.AddPolicy(permission, policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.AddRequirements(new PermissionRequirement(permission));
        });
    }
});
builder.Services.AddLogging(b =>
    b.AddSerilog(dispose: true)
);  
var app = builder.Build();

app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var failure = context.Features.Get<IExceptionHandlerFeature>()!;
    var operation = (failure.Endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()?.ActionName) switch
    {
        "Deposit" => "nạp tiền",
        "Withdraw" => "rút tiền",
        "TransferMoney" => "chuyển tiền",
        "Login" => "đăng nhập",
        "Register" => "tạo tài khoản",
        "GetBalanceByNumber" => "đọc số dư",
        "GetAccountInfoByNumber" => "đọc thông tin tài khoản",
        "GetTransactionHistoryByNumber" => "đọc lịch sử giao dịch",
        _ => "xử lý yêu cầu"
    };
    var cause = failure.Error switch
    {
        OracleException { Number: 12170 or 12514 or 12541 or 3113 or 3114 } => "Mất kết nối với cơ sở dữ liệu.",
        OracleException => "Cơ sở dữ liệu không xử lý được yêu cầu.",
        TimeoutException => "Hệ thống đã hết thời gian chờ.",
        _ => "Dịch vụ gặp lỗi xử lý."
    };
    var traceId = context.TraceIdentifier;
    app.Logger.LogError(failure.Error, "Lỗi khi {Operation}. Mã tra cứu {TraceId}", operation, traceId);
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { message = $"Có lỗi khi {operation}. {cause} Mã tra cứu: {traceId}", traceId });
}));

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseStaticFiles();
    app.UseSwaggerUI(options =>
        options.InjectStylesheet("/swagger-ui/custom.css"));
}

// app.UseHttpsRedirection();
app.UseAuthentication();   // xac dinh "ban la ai" tu token
app.UseAuthorization();

app.MapControllers();

app.Run();
