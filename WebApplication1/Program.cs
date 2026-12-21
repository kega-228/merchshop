using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using WebApplication1.Models;
using WebApplication1.Models.Mapping;
using WebApplication1.Models.Options;
using WebApplication1.Service;
using TokenOptions = WebApplication1.Models.Options.TokenOptions;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSerilog((services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});
builder.Services.AddOptions<ShopInfoOptions>()
    .Bind(builder.Configuration.GetSection("ShopInfo"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<TokenOptions>()
    .Bind(builder.Configuration.GetSection(TokenOptions.SectionName))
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
builder.Services.AddScoped<TokenService>();

builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        // Налаштування вимог до пароля
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequiredLength = 4;
        options.Password.RequiredUniqueChars = 0;

        options.User.RequireUniqueEmail = true; // Вимога унікальної електронної пошти

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5); // Час блокування після невдалих спроб входу
        options.Lockout.MaxFailedAccessAttempts = 5; // Максимальна кількість невдалих спроб входу

        options.SignIn.RequireConfirmedEmail = false; // Вимога підтвердження електронної пошти при вході
        options.SignIn.RequireConfirmedPhoneNumber = false; // Вимога підтвердження номера телефону при вході

    })
    .AddRoles<IdentityRole>() // Додати підтримку ролей
    .AddEntityFrameworkStores<ApiDbContext>() // Використовувати базу даних для зберігання користувачів та ролей
    .AddSignInManager();
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JwtKey cannot be null.");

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

            IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtKey)),
        };
    })
    .AddBearerToken(IdentityConstants.BearerScheme);

builder.Services.AddAutoMapper(o => { }, typeof(ProductMapperProfile));
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

    foreach (var role in new[] { Roles.User, Roles.Admin })
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

    const string adminEmail = "admin@merchshop.com";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new AppUser { UserName = adminEmail, Email = adminEmail, DisplayName = "Admin" };
        var res = await userManager.CreateAsync(admin, "admin1234");
        if (res.Succeeded) await userManager.AddToRoleAsync(admin, Roles.Admin);
    }
}
app.MapControllers();
app.UseSerilogRequestLogging();
// Configure the HTTP request pipeline.
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.Run();