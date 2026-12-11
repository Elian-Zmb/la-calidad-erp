using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LaCalidad.Web.Data;
using LaCalidad.Web.Infrastructure;
using LaCalidad.Web.Options;
using LaCalidad.Web.Security;
using LaCalidad.Web.Services;
using LaCalidad.Web.Services.Mongo;
using MongoDB.Driver;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// DbContexts (PostgreSQL / Npgsql)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDbContext<ApplicationIdentityContext>(options =>
    options.UseNpgsql(connectionString));

// ASP.NET Core Identity (privado, sin registro público)
builder.Services
    .AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationIdentityContext>();

// Sesión (.NET Session)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserSessionService, UserSessionService>();

// MongoDB (persistencia políglota)
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<MongoDbSettings>>().Value;
    var cs = string.IsNullOrWhiteSpace(settings.ConnectionString) ? "mongodb://localhost:27017" : settings.ConnectionString;
    return new MongoClient(cs);
});
builder.Services.AddSingleton<MongoDbContext>();
builder.Services.AddScoped<IMongoPersistenciaService, MongoPersistenciaService>();
builder.Services.AddScoped<IMongoAnalyticsService, MongoAnalyticsService>();

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
});
builder.Services.AddRazorPages();

var app = builder.Build();

// Índices MongoDB (resiliente: no bloquea si Mongo no está disponible)
using (var scope = app.Services.CreateScope())
{
    var mongo = scope.ServiceProvider.GetRequiredService<MongoDbContext>();
    await mongo.EnsureIndexesAsync();
}

// Seed de roles/usuario administrador inicial y datos operativos base (solo Development)
if (app.Environment.IsDevelopment())
{
    await IdentitySeed.RunAsync(app.Services, app.Configuration);
    await DomainSeed.RunAsync(app.Services);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Sesión debe estar antes de UseAuthentication()
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

// Bloqueo de registro público: solo el Administrador crea cuentas internamente.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Identity/Account/Register", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/Identity/Account/Login");
        return;
    }

    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();
