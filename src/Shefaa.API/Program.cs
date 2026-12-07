using System.Security.Claims;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.OpenApi;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Shefaa.API.Middleware;
using Shefaa.API.Validation;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Data;
using Shefaa.Data.Seed;
using Shefaa.Services;
using Shefaa.Services.Auth;
using Shefaa.API.Hubs;
using Shefaa.API.Jobs;
using Shefaa.API.Ocr;
using Shefaa.Services.Ocr;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("The Jwt section is not configured.");

if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
{
    throw new InvalidOperationException("Jwt:Key must be set and at least 32 characters. Use user-secrets in development.");
}

// ---- Data, services, identity ----
builder.Services.AddDataLayer(connectionString);
builder.Services.AddServicesLayer(builder.Configuration);
builder.Services.AddBackgroundJobs(connectionString); // BE3-08: Hangfire

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ShefaaDbContext>()
    .AddDefaultTokenProviders();

// ---- Authentication: JWT bearer only (no cookies, so CSRF does not apply to API calls) ----
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };

        // SignalR (WebSockets) cannot send an Authorization header from a browser, so hubs also accept the token in the query string (BE2-10).
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddSignalR();
// BE3-02: real-time notifications. Registered after AddServicesLayer, so it wins over the NullNotificationPusher fallback.
builder.Services.AddSingleton<Shefaa.Services.Notifications.INotificationPusher, SignalRNotificationPusher>();
builder.Services.AddSingleton<IImageTextReader, TesseractTextReader>();

// Rate limiting for sign-in, password recovery and phone OTP: 5 attempts per IP every 15 minutes (brute-force protection).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
            }));

    // Triage (BE3-09) may call a paid language model: 30 steps per user every 10 minutes.
    options.AddPolicy("triage", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
            }));
});

// ---- Reverse proxies ----
// Behind nginx (and Traefik on the server) the connection comes from the proxy, so the client IP that rate limiting
// uses is read from X-Forwarded-For. Proxy:Hops says how many proxies to trust; 0 (the default) trusts none.
var proxyHops = builder.Configuration.GetValue("Proxy:Hops", 0);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = proxyHops;
    // The proxies run in Docker networks whose addresses are not known ahead; the hop count is what limits trust.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// ---- HTTP ----
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Shefaa API", Version = "v1" });
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile), includeControllerXmlComments: true);

    // "Authorize" button: paste the access token from /api/auth/login once, and Swagger sends it on every call.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Access token from POST /api/auth/login (without the word Bearer).",
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
        options.AddPolicy("Frontend", policy => policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();

// ---- Database and seed data ----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShefaaDbContext>();
    await db.Database.MigrateAsync();

    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
        app.Configuration["Seed:AdminEmail"],
        app.Configuration["Seed:AdminPassword"]);

    await CatalogSeeder.SeedAsync(db); // New line (BE2 - 01)

    // Demo data for presentations, once (docs/RUN-LOCAL.md). Off unless Seed:Demo is true.
    if (app.Configuration.GetValue<bool>("Seed:Demo"))
    {
        await DemoSeeder.SeedAsync(
            db,
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            scope.ServiceProvider.GetRequiredService<IFileStorage>(),
            app.Configuration["Seed:DemoPassword"]);
    }
}

// ---- Pipeline ----
if (proxyHops > 0) app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<NotificationHub>("/hubs/notifications");
app.UseBackgroundJobs(); // BE3-08: recurring jobs and the development dashboard

app.Run();
