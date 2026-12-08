using System.Text;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StoreApi.Authorization;
using StoreApi.Controllers;
using StoreApi.Data;
using StoreApi.Mapping;
using StoreApi.Models;
using StoreApi.Repositories;
using StoreApi.Services;
using StoreApi.Swagger;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ---- БД, AutoMapper, DI ----
builder.Services.AddDbContext<StoreDbContext>(o => o.UseSqlServer(cfg.GetConnectionString("Default")));
builder.Services.AddAutoMapper(typeof(MappingProfile));
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.Configure<JwtOptions>(cfg.GetSection("Jwt"));
builder.Services.AddSingleton<IJwtService, JwtService>();

// ---- JWT-аутентификация ----
var jwt = cfg.GetSection("Jwt").Get<JwtOptions>()!;
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // оставляем короткие имена claims: sub, name, role
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.FromSeconds(10),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

// ---- Авторизация: role-based и resource-based политики ----
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy(Policies.AdminOnly, p => p.RequireRole(AppRoles.Admin));
    o.AddPolicy(Policies.StaffOnly, p => p.RequireRole(AppRoles.Admin, AppRoles.Manager));
    o.AddPolicy(Policies.OwnerOrAdmin, p => p.AddRequirements(new ResourceOwnerRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, ResourceOwnerHandler>();

// ---- CORS: конкретные origin из конфигурации ----
var origins = cfg.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddPolicy("Frontend", p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Retry-After")));

// ---- Rate limiting на входе (по IP) ----
var permit = cfg.GetValue("RateLimiting:LoginPermitLimit", 5);
var window = cfg.GetValue("RateLimiting:LoginWindowSeconds", 60);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permit, Window = TimeSpan.FromSeconds(window), QueueLimit = 0
        }));
    o.OnRejected = async (ctx, ct) =>
    {
        if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            ctx.HttpContext.Response.Headers["Retry-After"] = ((int)retry.TotalSeconds).ToString();
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Слишком много попыток входа. Повторите позже." }, ct);
    };
});

// ---- Версионирование: версия в query-параметре api-version ----
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = false;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new QueryStringApiVersionReader("api-version");
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = false;
});

// ---- Swagger: один документ, выбор версии в параметрах метода ----
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("all", new OpenApiInfo
    {
        Title = "Store API — выбор версии в методе",
        Version = "all",
        Description = "В Products выберите api-version = 1.0 или 2.0 в параметрах каждого HTTP-метода."
    });
    options.DocInclusionPredicate((documentName, description) => true);

    options.ResolveConflictingActions(descriptions =>
    {
        var candidates = descriptions.ToArray();
        var actionMethods = candidates
            .Select(d => (d.ActionDescriptor as ControllerActionDescriptor)?.MethodInfo)
            .Distinct()
            .ToArray();

        var isSameAction = actionMethods.Length == 1 && actionMethods[0] is not null;
        var isProductsGetVersions = candidates.Length >= 2 &&
            candidates.All(d => d.ActionDescriptor is ControllerActionDescriptor cad &&
                cad.ControllerTypeInfo.AsType() == typeof(ProductsController) &&
                (cad.ActionName == "Get" || cad.ActionName == "GetV2")) &&
            candidates
                .Select(d => ((ControllerActionDescriptor)d.ActionDescriptor).ActionName)
                .Distinct()
                .Count() == 2;

        if (!isSameAction && !isProductsGetVersions)
        {
            throw new InvalidOperationException(
                "Swagger: неожиданный конфликт двух разных операций: " +
                string.Join(", ", candidates.Select(d => d.ActionDescriptor.DisplayName)));
        }

        if (isProductsGetVersions)
        {
            return candidates.First(d =>
                ((ControllerActionDescriptor)d.ActionDescriptor).ActionName == "Get");
        }

        return candidates[0];
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        In = ParameterLocation.Header, Description = "Вставьте JWT-токен, полученный в /api/auth/login"
    });
    options.OperationFilter<AuthorizeOperationFilter>();
    options.OperationFilter<ApiVersionDropdownOperationFilter>();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    await DbSeeder.FixSeedPasswordsAsync(
        scope.ServiceProvider.GetRequiredService<StoreDbContext>(),
        scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/all/swagger.json", "Store API — все версии");
    });
}

app.UseCors("Frontend"); // до остального, чтобы CORS-заголовки были и в 401/403/429

app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (AppException ex)
    {
        ctx.Response.StatusCode = ex.StatusCode;
        await ctx.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
