using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PipelineAPI.Data;
using PipelineAPI.Middleware;
using PipelineAPI.Options;
using PipelineAPI.Repositories;
using PipelineAPI.Repositories.Interfaces;
using PipelineAPI.Services;
using PipelineAPI.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "PipelineAPI", Version = "v1" });

    // Add the "Authorize" button to Swagger UI so a pasted JWT is sent as a
    // Bearer header on every request — makes the protected endpoints testable.
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste your JWT token here (without the 'Bearer ' prefix)."
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// EF Core with SQLite. Swapping to SQL Server in production is a one-line
// change here plus the connection string — entities and migrations are identical.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Repository layer — scoped so each request gets its own instance sharing the
// request's DbContext. No service or controller ever touches AppDbContext directly.
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IContactRepository, ContactRepository>();
builder.Services.AddScoped<INoteRepository, NoteRepository>();

// Application services.
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IContactService, ContactService>();
builder.Services.AddScoped<INoteService, NoteService>();

// JWT settings via the options pattern, bound from the "Jwt" config section.
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));

// Keep the "sub" claim named "sub" instead of letting the handler remap it to
// the long ClaimTypes.NameIdentifier URI. Lets controllers read sub directly.
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

// Authentication: validate the signature, issuer, and lifetime of every bearer
// token. Audience validation is off — this API issues tokens only for itself.
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };
    });

builder.Services.AddAuthorization();

// Centralized exception handling — every unhandled exception becomes a
// consistent JSON body with the right status code (see GlobalExceptionHandler).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Apply any pending migrations on startup so a fresh container (or clone) comes
// up with a ready database and zero manual `dotnet ef` steps.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Our handler is authoritative in every environment, so API consumers always
// get the same JSON error shape. (We skip the HTML developer exception page —
// the real exception is still captured in the logs.)
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Order matters: authentication (who are you?) must run before authorization
// (are you allowed?). Swapping these makes every [Authorize] endpoint 401.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
