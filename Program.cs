using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Data;
using OpenskyHRM.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Add database contexts
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<MasterDbContext>(options =>
    options.UseSqlServer(connectionString));

// Add custom services
builder.Services.AddSingleton<TenantDbContextFactory>();
builder.Services.AddScoped<IEmailService, SendGridEmailService>();
builder.Services.AddScoped<ICompanyRegistrationService, CompanyRegistrationService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IPermissionSeederService, PermissionSeederService>();

var app = builder.Build();

// Ensure master database tables exist and seed user mappings
using (var scope = app.Services.CreateScope())
{
    var masterContext = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
    var tenantFactory = scope.ServiceProvider.GetRequiredService<TenantDbContextFactory>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<UserMappingSeederService>>();
    
    var seeder = new UserMappingSeederService(masterContext, tenantFactory, logger);
    await seeder.SeedUserMappingsAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
