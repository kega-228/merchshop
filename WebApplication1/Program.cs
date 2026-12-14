using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WebApplication1.Models;
using WebApplication1.Models.Mapping;
using WebApplication1.Models.Options;
using WebApplication1.Service;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOptions<ShopInfoOptions>()
    .Bind(builder.Configuration.GetSection("ShopInfo"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddDbContext<ApiDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IProductService, ProductService>();

//var jwtKey = builder.Configuration["JwtKey"] ?? throw new InvalidOperationException("JwtKey cannot be null.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],

            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            //IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtKey)),
        };
    });

builder.Services.AddAutoMapper(o => { }, typeof(ProductMapperProfile));
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
var app = builder.Build();
app.MapControllers();
// Configure the HTTP request pipeline.
app.UseStaticFiles();
app.Run();