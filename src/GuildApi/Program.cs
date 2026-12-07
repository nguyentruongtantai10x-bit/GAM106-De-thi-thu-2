using System.Text;
using System.Text.Json;
using GuildApi.Auth;
using GuildApi.Data;
using GuildApi.Models;
using GuildApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MySql")
    ?? "Server=localhost;Database=gam106_guild;Uid=root;Pwd=CHANGE_ME;CharSet=utf8mb4;";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(connectionString));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "GAM106 Guild API", Version = "v1" });
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? "DEV_KEY_CHANGE_ME_12345678901234567890";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "GuildApi",
            ValidAudience = "GuildApi",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies["guild_token"];
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                return context.Response.WriteAsync(JsonSerializer.Serialize(new { message = "Chưa xác thực hoặc token không hợp lệ" }));
            },
            OnForbidden = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";
                return context.Response.WriteAsync(JsonSerializer.Serialize(new { message = "Không có quyền thực hiện chức năng này" }));
            }
        };
    });

builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton<TokenRevocation>();
builder.Services.AddScoped<IAuthorizationHandler, PlayerStatusHandler>();
builder.Services.AddScoped<IAuthorizationHandler, RoleHandler>();
builder.Services.AddScoped<IAuthorizationHandler, GuildRankHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Player", policy => policy.RequireAuthenticatedUser().AddRequirements(new PlayerStatusRequirement()));
    options.AddPolicy("Admin", policy => policy.RequireAuthenticatedUser()
        .AddRequirements(new PlayerStatusRequirement(), new RoleRequirement(Roles.Admin)));
    options.AddPolicy("Member", policy => policy.RequireAuthenticatedUser()
        .AddRequirements(new PlayerStatusRequirement(), new GuildRankRequirement(Ranks.Leader, Ranks.Officer, Ranks.Member)));
    options.AddPolicy("Officer", policy => policy.RequireAuthenticatedUser()
        .AddRequirements(new PlayerStatusRequirement(), new GuildRankRequirement(Ranks.Leader, Ranks.Officer)));
    options.AddPolicy("Leader", policy => policy.RequireAuthenticatedUser()
        .AddRequirements(new PlayerStatusRequirement(), new GuildRankRequirement(Ranks.Leader)));
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (AppException ex)
    {
        if (context.Response.HasStarted) throw;
        context.Response.Clear();
        context.Response.StatusCode = ex.Status;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { message = ex.Message }));
    }
    catch (Exception)
    {
        if (context.Response.HasStarted) throw;
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { message = "Đã xảy ra lỗi máy chủ" }));
    }
});

app.UseSwagger();
app.UseSwaggerUI(options => { options.SwaggerEndpoint("/swagger/v1/swagger.json", "GAM106 Guild API"); options.RoutePrefix = string.Empty; });
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await Seeder.SeedAsync(db);
}

app.Run();
