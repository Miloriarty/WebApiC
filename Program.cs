using System.Text;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using WebApi.Auth;
using WebApi.Infrastructure;
using WebApi.Mapping;
using WebApi.Models;
using WebApi.Repositories;

const string FrontendCors = "Frontend";
const string SwaggerDocName = "api";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Версионирование API: версия читается только из query string (?api-version=1.0).
// Версия по умолчанию 1.0, но без api-version запрос НЕ получает её автоматически —
// для версионируемых контроллеров он завершится 400 ApiVersionUnspecified.
// ReportApiVersions добавляет заголовки api-supported-versions / api-deprecated-versions.
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = false;
        options.ReportApiVersions = true;
        options.ApiVersionReader = new QueryStringApiVersionReader(ApiVersions.QueryParameter);
    })
    .AddMvc()
    // ApiExplorer описывает каждую версию отдельной группой (v1, v2) и добавляет
    // к операциям параметр api-version — это данные, по которым строится Swagger
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
    });

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAutoMapper(typeof(MappingProfile));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

var layerTypes = typeof(Program).Assembly.GetTypes().Where(t =>
    t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false, IsNested: false } &&
    t.Namespace is "WebApi.Repositories" or "WebApi.Services");
foreach (var type in layerTypes)
    foreach (var contract in type.GetInterfaces())
        builder.Services.AddScoped(contract, type);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DbExceptionHandler>();

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwt = jwtSection.Get<JwtOptions>();
if (jwt is null || string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException(
        "В конфигурации не задана секция Jwt или ключ Jwt:Key короче 32 байт");

builder.Services.Configure<JwtOptions>(jwtSection);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.UniqueName,
            RoleClaimType = "role"
        };
    });

builder.Services.AddScoped<IAuthorizationHandler, OwnerOrAdminHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));
    options.AddPolicy(Policies.OwnerOrAdmin, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new OwnerOrAdminRequirement()));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(FrontendCors, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("X-Total-Count", "Retry-After")));

var loginPermitLimit = builder.Configuration.GetValue("RateLimiting:Login:PermitLimit", 5);
var loginWindowSeconds = builder.Configuration.GetValue("RateLimiting:Login:WindowSeconds", 60);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        var http = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many login attempts",
                Detail = $"No more than {loginPermitLimit} attempts per {loginWindowSeconds} s are allowed. Try again later."
            }
        });
    };
    options.AddPolicy(RateLimitPolicies.Login, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = loginPermitLimit,
            Window = TimeSpan.FromSeconds(loginWindowSeconds),
            QueueLimit = 0
        }));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Один документ на все версии; нужная версия выбирается в каждой операции
    // выпадающим списком api-version (ApiVersionDropdownOperationFilter)
    options.SwaggerDoc(SwaggerDocName, new OpenApiInfo
    {
        Title = "WebApi",
        Version = $"{ApiVersions.V1}, {ApiVersions.V2}",
        Description = "Версия API передаётся параметром ?api-version=. ProductController: 1.0 и 2.0, " +
                      "остальные контроллеры от версии не зависят."
    });
    // ApiExplorer раскладывает операции по группам v1/v2, а документ у нас один — включаем все
    options.DocInclusionPredicate((_, _) => true);
    // Одинаковые маршрут+метод из разных версий объединяются; прочие конфликты остаются ошибкой
    options.ResolveConflictingActions(ApiVersionConflictResolver.Resolve);
    options.OperationFilter<ApiVersionDropdownOperationFilter>();

    options.AddSecurityDefinition(AuthorizeOperationFilter.SchemeName, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Access-токен из ответа /api/Auth/login (без префикса Bearer)"
    });
    options.OperationFilter<AuthorizeOperationFilter>();
});

var app = builder.Build();

await DbSeeder.SeedAsync(app.Services, app.Configuration);

app.UseExceptionHandler();

app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint($"/swagger/{SwaggerDocName}/swagger.json", "WebApi (1.0, 2.0)"));
}

app.UseHttpsRedirection();

app.UseCors(FrontendCors);

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
