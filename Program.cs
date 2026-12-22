using System.Text.Json.Serialization;
using Backend.Data;
using Backend.Data.Seeding;
using Backend.Infrastructure;
using Backend.Modules.InventarioCompra.Services;
using Backend.Modules.PedidosPromociones.Services;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "FrontendCors";

// Base de datos PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configuración y servicio JWT desacoplado (sin claves hardcodeadas en código)
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<CarritoMergeService>();
builder.Services.AddScoped<OrderWorkflowService>();

// Configuración de CORS para el Frontend
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowCredentials();
        }
        else if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(_ => true)
                .AllowCredentials();
        }

        policy.AllowAnyMethod()
            .WithHeaders("Content-Type", "Accept", "Authorization", "X-Token-Sesion", "X-Requested-With")
            .WithExposedHeaders("X-Total-Count");
    });
});

// Manejo global de excepciones unificado con ProblemDetails
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Controladores y normalización UTC para DateTime (compatibilidad timestamptz en Npgsql)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
    });

builder.Services.AddOpenApi();

var app = builder.Build();

// Seeding idempotente de datos ficticios (solo Development)
if (app.Environment.IsDevelopment())
{
    var soloSeed = args.Contains("--seed-only", StringComparer.OrdinalIgnoreCase);
    await DataSeeder.SeedAsync(app.Services, propagarErrores: soloSeed);

    if (soloSeed)
        return;
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors(FrontendCorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();
