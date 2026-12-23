using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Sistema_Produccion_3_Backend.ApiKey;
using Sistema_Produccion_3_Backend.AutomapperProfiles;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services;
using Sistema_Produccion_3_Backend.Services.Automatizacion;
using Sistema_Produccion_3_Backend.Services.Correo;
using Sistema_Produccion_3_Backend.Services.SAP.HANA;
using Sistema_Produccion_3_Backend.Services.RequestLock;
using Sistema_Produccion_3_Backend.Services.Flags;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Permisos;
using Sistema_Produccion_3_Backend.Services.Anexos;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Logistica;
using Sistema_Produccion_3_Backend.Validators.Auth;
using Sistema_Produccion_3_Backend.Validators.ProductoTerminado;
using Sistema_Produccion_3_Backend.Controllers.GoogleChat;
using Sistema_Produccion_3_Backend.Controllers.Test; // TEMPORAL - borrar después de la prueba de correo
using System.Text;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Configuración de la base de datos
builder.Services.AddDbContext<base_nuevaContext>(options =>
    options.UseSqlServer("name=ConnectionStrings:Prod3Connection"));

builder.Services.AddScoped<base_nuevaContextProcedures>();

// Documentación sobre Swagger/OpenAPI https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Webhook
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();

// Configuración de HttpClient para llamadas HTTP
builder.Services.AddHttpClient();
builder.Services.AddHostedService<ReconciliacionOfService>();
builder.Services.AddHostedService<TiemposEstimadosService>();
builder.Services.AddHostedService<VigilanteVencimientosService>();
builder.Services.AddScoped<rechazosReclamosWebhook>();

// Alertas de aprobacion SAP B1 por correo
builder.Services.Configure<AlertasAprobacionOptions>(builder.Configuration.GetSection(AlertasAprobacionOptions.Seccion));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.Seccion));
builder.Services.AddScoped<AprobacionesSapRepository>();
builder.Services.AddScoped<ICorreoService, SmtpCorreoService>();
builder.Services.AddHostedService<AlertasAprobacionSapService>();
// AUTOMAPPER
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly)); // MappingProfile y los perfiles por módulo

// API KEY de seguridad ------------------------------------------------------------
builder.Services.AddTransient<IApiKeyValidation, ApiKeyValidation>();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidarApiEndpoint>(); // Registrar el filtro globalmente
});

builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("apiKey", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "apiKey",
        Type = SecuritySchemeType.ApiKey,
        Description = "API Key needed to access the endpoints"
    });

    // Token JWT del login (Auth/login). Lo piden los endpoints con [Authorize], como los de Logística.
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pega solo el token devuelto por Auth/login, sin la palabra Bearer."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "apiKey"
                }
            },
            new string[] {}
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

builder.Services.AddSingleton<IRequestLockService, RequestLockService>();

//---------------------------------------------------------------------------------

//flags
builder.Services.AddScoped<IFlagService, FlagService>();

// Servicios de Autenticación de Usuarios
builder.Services.AddScoped<IAuthService, AuthService>();

// Usuario del token, permisos por rol y anexos (base de Logística)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
builder.Services.AddScoped<IPermisoService, PermisoService>();
builder.Services.Configure<AnexoOptions>(builder.Configuration.GetSection(AnexoOptions.Seccion));
builder.Services.AddScoped<IAnexoService, AnexoService>();
builder.Services.AddScoped<LogisticaExceptionFilter>();

// Logística
builder.Services.AddScoped<ICatalogoLogisticaService, CatalogoLogisticaService>();
builder.Services.AddScoped<IVehiculoService, VehiculoService>();
builder.Services.AddScoped<IGestionLogisticaService, GestionLogisticaService>();
builder.Services.AddScoped<IGiraRutaService, GiraRutaService>();
builder.Services.AddScoped<IGiraMotoristaService, GiraMotoristaService>();
builder.Services.AddScoped<IPorteriaService, PorteriaService>();
builder.Services.AddScoped<IAccionesMotoristaService, AccionesMotoristaService>();
builder.Services.AddScoped<ILiquidacionGiraService, LiquidacionGiraService>();
builder.Services.AddScoped<IIncidenciaGiraService, IncidenciaGiraService>();
builder.Services.AddScoped<DocumentoSapLogisticaRepository>();
builder.Services.AddScoped<IDocumentoSapLogisticaService, DocumentoSapLogisticaService>();

// Configuración de comportamiento de errores de validación
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
                            .Where(e => e.Value.Errors.Count > 0)
                            .Select(e => new
                            {
                                field = e.Key,
                                error = e.Value.Errors.First().ErrorMessage
                            })
                            .ToArray();
        return new BadRequestObjectResult(new { message = "Errores de validación", errors });
    };
});

// Definir los validadores
builder.Services.AddValidatorsFromAssemblyContaining<RegisterValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<PTerminadoValidator>();
builder.Services.AddFluentValidationAutoValidation();

// Habilitar Cors
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllOrigins",
        builder =>
        {
            builder.AllowAnyOrigin();
            builder.AllowAnyHeader();
            builder.AllowAnyMethod();
        });
});

// Configuración de JWT
var key = builder.Configuration.GetValue<string>("JWTSetting:securitykey");
var keyBytes = Encoding.ASCII.GetBytes(key);

builder.Services.AddAuthentication(config =>
{
    config.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    config.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(config =>
{
    config.RequireHttpsMetadata = false;
    config.SaveToken = true;
    config.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});
                                                                                                                        
var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseCors("AllowAllOrigins");

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseAuthentication(); // Middleware de autenticación JWT
app.UseAuthorization();  // Middleware de autorización

app.MapControllers();

// TEMPORAL - borrar después de la prueba de correo
if (app.Environment.IsDevelopment())
{
    app.MapTestCorreo(); // TEMPORAL - borrar después de la prueba de correo
}

app.Run();
