using System.IdentityModel.Tokens.Jwt;
using Microsoft.OpenApi.Models;
using Quote.Infrastructure;
using Quote.Server;
using QuoteClean.Application;
using QuoteClean.Infrastructure;
using QuoteClean.Infrastructure.Persistence;

// CRITICAL: disable built-in claim-type remapping.
// JwtSecurityTokenHandler remaps short names like "role" to long URIs (ClaimTypes.Role).
// This breaks [Authorize(Roles="Admin")] when RoleClaimType = "role".
//JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
//JwtSecurityTokenHandler.DefaultOutboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

// Layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// CORS
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:3000", "http://localhost:5173"];

builder.Services.AddCors(opts =>
    opts.AddPolicy("FrontEnd", p =>
        p.WithOrigins(allowedOrigins)
         .AllowAnyHeader()
         .AllowAnyMethod()));

// MVC + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Quoting POC - Clean Architecture",
        Version = "v1",
        Description = "CQRS without MediatR, Clean Architecture, .NET 8"
    });
    // Use Http scheme so Swagger sends "Bearer {token}" automatically
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Bearer. Paste your token (without 'Bearer ' prefix).",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {{
        new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        },
        Array.Empty<string>()
    }});
});

var app = builder.Build();

// Seed DB
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Middleware pipeline - ORDER MATTERS
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Quoting POC v1"));
}

app.UseCors("FrontEnd");
app.UseAuthentication();   // 1. Authenticate (populate User)
app.UseAuthorization();    // 2. Authorize (check [Authorize] attributes)
app.UseMiddleware<ExceptionHandlingMiddleware>(); // 3. Handle domain exceptions
app.MapControllers();
app.MapFallbackToFile("/index.html");

app.Run();
