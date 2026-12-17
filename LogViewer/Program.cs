using LogViewer.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Outside Development, refuse to start unless a real admin login is supplied,
// e.g. via the AdminCredentials__Username / AdminCredentials__Password environment variables.
if (!builder.Environment.IsDevelopment())
{
    var admin = builder.Configuration.GetSection("AdminCredentials").Get<LogViewer.Models.AdminConfig>();
    if (admin is null
        || string.IsNullOrWhiteSpace(admin.Username) || admin.Username.StartsWith("<")
        || string.IsNullOrWhiteSpace(admin.Password) || admin.Password.StartsWith("<"))
    {
        throw new InvalidOperationException(
            "Admin login is not configured. Set the AdminCredentials__Username and AdminCredentials__Password environment variables.");
    }
}

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "LogViewerAuth";
        options.Cookie.HttpOnly = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(1);
        options.SlidingExpiration = true;
    });

// Keep the cookie-signing keys in config/keys (a volume in Docker) so logins survive redeploys
builder.Services.AddDataProtection()
    .SetApplicationName("LogViewer")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "config", "keys")));

// Add custom services
builder.Services.AddScoped<LogReaderService>();
builder.Services.AddScoped<AdminService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

//app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Text("ok"));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
