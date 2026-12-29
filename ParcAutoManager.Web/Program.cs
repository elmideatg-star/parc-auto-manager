using Microsoft.AspNetCore.Authentication.Cookies;
using ParcAutoManager.Web.Middleware;
using ParcAutoManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configurer le dossier de données (hors du dossier du programme)
var dataDirectory = builder.Configuration["DataDirectory"];
if (string.IsNullOrWhiteSpace(dataDirectory))
{
    dataDirectory = Path.Combine(Path.GetTempPath(), "ParcAutoManager");
    builder.Configuration["DataDirectory"] = dataDirectory;
}

// Enregistrer les services en singleton
builder.Services.AddSingleton<DatabaseService>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<EmployeeService>();
builder.Services.AddSingleton<VehiculeService>();
builder.Services.AddSingleton<ReservationService>();
builder.Services.AddSingleton<PlanningService>();
builder.Services.AddSingleton<EntretienIncidentService>();
builder.Services.AddSingleton<StatistiquesService>();
builder.Services.AddSingleton<ParametreService>();

// Configurer la session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Configurer l'authentification par cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ParcAutoManager.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.ReturnUrlParameter = "returnUrl";
    });

// Configurer l'autorisation
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Administrateur", policy =>
        policy.RequireRole("Administrateur"));
    options.AddPolicy("Responsable", policy =>
        policy.RequireRole("Administrateur", "Responsable"));
    options.AddPolicy(" Employe", policy =>
        policy.RequireRole("Administrateur", "Responsable", " Employe"));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// En-têtes de sécurité
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseCustomAuthorization();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Route de santé (accessible sans authentification)
app.MapGet("/sante", (DatabaseService db) =>
{
    if (db.HealthCheck())
    {
        return Results.Text("OK");
    }
    return Results.Text("ERREUR");
});

app.Run();
