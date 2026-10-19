using System.Text;
using LawyerAssistant.Api.Endpoints;
using LawyerAssistant.Api.Middleware;
using LawyerAssistant.Api.Office;
using LawyerAssistant.Application;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Infrastructure;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());
builder.Services.AddOpenApi();
builder.Services.AddHttpClient<OfficeService>();
builder.Services.AddSingleton<OfficeLocks>();
builder.Services.AddHostedService<RecurringBillingWorker>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ---- JWT authentication ----
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>();
if (jwt is null || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 characters.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;   // keep claim names exactly as we wrote them: sub, email, role
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

// A signed-in account with no role (just registered) passes neither policy, so it can reach nothing.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireRole(Roles.Admin, Roles.Lawyer))
    .AddPolicy(Policies.AnyRole, p => p.RequireRole(Roles.Admin, Roles.Lawyer, Roles.Client));

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();     // browse at /scalar
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuth();
app.MapAccount();
app.MapUsers();
app.MapClients();
app.MapCases();
app.MapDocuments();
app.MapDashboard();
app.MapScheduling();
app.MapOffice();
app.MapBilling();
app.MapTenants();

// Dev: apply migrations automatically. Always: make sure roles + first admin exist.
await app.Services.InitializeDatabaseAsync(migrate: app.Environment.IsDevelopment());

app.Run();
