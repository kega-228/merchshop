using FluentValidation;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Models.Mapping;
using WebApplication1.Service;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ApiDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ProductService>();

builder.Services.AddAutoMapper(o => { }, typeof(ProductMapperProfile));
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
var app = builder.Build();
app.MapControllers();
// Configure the HTTP request pipeline.
app.UseStaticFiles();
app.Run();