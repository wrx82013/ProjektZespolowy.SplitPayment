using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using ProjektZespolowy.SplitPayment.Data;
using ProjektZespolowy.SplitPayment.Services;
using Swashbuckle.AspNetCore.Filters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configure DbContext with SQLite
builder.Services.AddDbContext<SplitPaymentDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register services
builder.Services.AddScoped<ISplitPaymentService, SplitPaymentService>();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(builder.Configuration["FrontendUrl"] ?? "https://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Split Payment Microservice API",
        Version = "v1",
        Description = @"# Mikroserwis Split Payment

API do obsługi rozdzielonych płatności z dwoma trybami:

## 🎯 Tryby działania

### 1. Podział Procentowy (SplitType = 0)
Określasz procenty dla każdego użytkownika, system automatycznie kalkuluje kwoty.

**Przykład:** 100 zł dzielone 40%, 35%, 25% → 40 zł, 35 zł, 25 zł

### 2. Podział Niestandardowy (SplitType = 1)
Określasz dokładne kwoty dla każdego użytkownika.

**Przykład:** Maciej 10.39 zł, Grzegorz 9.99 zł, Karol 6.00 zł = 26.38 zł

## 📋 Walidacja

- **Procentowy:** Suma procentów musi wynosić 100%
- **Niestandardowy:** Suma kwot musi równać się totalAmount
- **Wspólne:** Wszystkie pola użytkownika są wymagane

## 🔗 Odpowiedź

Każdy request zwraca:
- ID transakcji
- Kalkulacje dla każdego użytkownika
- URL do frontendu: `{FrontendUrl}/payment/{requestId}`

## 💡 Użyj przykładów poniżej do testowania!",
        Contact = new OpenApiContact
        {
            Name = "Support",
            Email = "support@splitpayment.com"
        }
    });

    c.EnableAnnotations();
    c.ExampleFilters();

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddSwaggerExamplesFromAssemblyOf<Program>();

var app = builder.Build();

// Auto-migrate database on startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SplitPaymentDbContext>();
    dbContext.Database.Migrate();
}

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Split Payment API v1");
        c.DefaultModelsExpandDepth(-1); // Hide schemas section
        c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.List);
        c.DisplayRequestDuration();
    });
//}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.Run();
