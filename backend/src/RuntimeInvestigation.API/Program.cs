using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RuntimeInvestigation.API.Models;
using RuntimeInvestigation.Application.Features.Applications;
using RuntimeInvestigation.Application.Features.Investigations;
using RuntimeInvestigation.Application.Features.Probes;
using RuntimeInvestigation.Application.Features.Users;
using RuntimeInvestigation.Infrastructure.Persistence.Repositories;
using RuntimeInvestigation.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200" };
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton(resolver => resolver.GetRequiredService<Microsoft.Extensions.Options.IOptions<MongoDbSettings>>().Value);
builder.Services.AddScoped<IApplicationRepository, MongoApplicationRepository>();
builder.Services.AddScoped<IInvestigationRepository, MongoInvestigationRepository>();
builder.Services.AddScoped<IProbeRepository, MongoProbeRepository>();
builder.Services.AddScoped<IProbeResultRepository, MongoProbeResultRepository>();
builder.Services.AddScoped<IUserRepository, MongoUserRepository>();
builder.Services.AddScoped<RuntimeInvestigation.Application.Features.Templates.ITemplateRepository, MongoTemplateRepository>();
builder.Services.AddSingleton<DemoWorkflowStore>();
builder.Services.AddSingleton<AuditLog>();


var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
jwtSettings.SigningKey = JwtSettings.ResolveSigningKey(
    jwtSettings.SigningKey, builder.Environment.IsDevelopment());
builder.Services.AddSingleton(jwtSettings);
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey));

var mongoConnection = builder.Configuration["MongoDb:ConnectionString"];
if (string.IsNullOrWhiteSpace(mongoConnection) && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "MongoDb:ConnectionString is not configured. Set the MongoDb__ConnectionString " +
        "environment variable outside Development.");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = signingKey,
        ValidateLifetime = true
    };
});

builder.Services.AddScoped<RuntimeInvestigation.Application.Common.Interfaces.ITenantContext, RuntimeInvestigation.Application.Common.Interfaces.TenantContext>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<InvestigationService>();
builder.Services.AddScoped<ProbeService>();
builder.Services.AddScoped<RuntimeInvestigation.Application.Features.Users.UserService>();
builder.Services.AddScoped<RuntimeInvestigation.Application.Features.Templates.TemplateService>();
builder.Services.AddScoped<RuntimeInvestigation.Application.Features.Approval.ApprovalService>();
builder.Services.AddSingleton<MockAgentProbeDispatcher>();
builder.Services.AddSingleton<IProbeDispatcher>(sp => sp.GetRequiredService<MockAgentProbeDispatcher>());
builder.Services.AddSingleton<RuntimeInvestigation.Application.Features.Probes.IAgentDispatcher>(sp => sp.GetRequiredService<MockAgentProbeDispatcher>());
builder.Services.AddHostedService<ProbeExpirationService>();

var app = builder.Build();

// Demo seeding is opt-in (Demo__Seed=true, set by docker-compose / hosted demo).
// Idempotent: safe on every startup. Retries briefly while MongoDB comes up.
if (builder.Configuration.GetValue<bool>("Demo:Seed"))
{
    for (var attempt = 1; attempt <= 15; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            await RuntimeInvestigation.Infrastructure.Persistence.DemoSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<RuntimeInvestigation.Application.Features.Users.IUserRepository>(),
                scope.ServiceProvider.GetRequiredService<IApplicationRepository>(),
                scope.ServiceProvider.GetRequiredService<RuntimeInvestigation.Application.Features.Templates.ITemplateRepository>());
            app.Logger.LogInformation("Demo seed complete (tenant, demo users, PaymentApi, templates).");
            break;
        }
        catch (Exception ex) when (attempt < 15)
        {
            app.Logger.LogWarning("Demo seed attempt {Attempt} failed ({Message}); retrying...", attempt, ex.Message);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var disableHttpsRedirection = builder.Configuration.GetValue<bool>("DisableHttpsRedirection");
if (!disableHttpsRedirection)
{
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseMiddleware<RuntimeInvestigation.API.Middleware.TenantContextMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");

app.Run();

public partial class Program {}
