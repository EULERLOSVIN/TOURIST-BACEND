using Application.Interfaces;
using Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repositories;

var builder = WebApplication.CreateBuilder(args);

// ========================================================================
// 🚨 CONFIGURACIÓN DE CORS (Agregar este bloque)
// ========================================================================
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy("AllowOrigin", policy =>
//    {
//        policy.WithOrigins("http://localhost:4200") // El puerto por defecto donde corre tu Angular
//              .AllowAnyHeader()
//              .AllowAnyMethod();
//    });
//});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowOrigin", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// 1. Extraemos la ApiKey de ImgBB
string imgBBApiKey = builder.Configuration["ImgBB:ApiKey"] ?? string.Empty;

// 2. Registramos el HttpClient y resolvemos el servicio manualmente para pasar el string
builder.Services.AddHttpClient(); // Registra la infraestructura base de HttpClient
builder.Services.AddScoped<IStorageService>(provider =>
{
    var httpClient = provider.GetRequiredService<IHttpClientFactory>().CreateClient();
    return new ImgBBStorageService(httpClient, imgBBApiKey);
});

// Registrar MediatR y escanear los Handlers
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Application.Features.Authentication.Commands.RegisterCommand).Assembly));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//// Registrar el contexto apuntando a la cadena de conexión de appsettings.json
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Registrar el repositorio de autenticación en el contenedor de inversión de control (IoC)
builder.Services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
builder.Services.AddScoped<IPlaceRepository, PlaceRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IPublicityRepository, PublicityRepository>();
builder.Services.AddScoped<IItineraryRepository, ItineraryRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Aquí es donde se activa la política que acabamos de crear arriba
app.UseCors("AllowOrigin");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

