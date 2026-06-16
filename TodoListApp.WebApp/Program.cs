#pragma warning disable SA1200
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Services;
#pragma warning restore SA1200

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configure HttpClient for API service
builder.Services.AddHttpClient<ITodoListWebApiService, TodoListWebApiService>(client =>
{
    // Get API URL from configuration
    var apiUrl = builder.Configuration["ApiSettings:BaseUrl"]
                 ?? "https://localhost:7001"; // Default

    client.BaseAddress = new Uri(apiUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");

    // Bearer token
    var apiKey = builder.Configuration["ApiSettings:ApiKey"];
    if (!string.IsNullOrEmpty(apiKey))
    {
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
    }

    client.Timeout = TimeSpan.FromSeconds(30);
});

// Configure HttpClient for Authentication Service
builder.Services.AddHttpClient<IAuthenticationService, AuthenticationService>(client =>
{
    var apiUrl = builder.Configuration["ApiSettings:BaseUrl"]
                 ?? "https://localhost:7001";
    client.BaseAddress = new Uri(apiUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

// Add HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Add Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
#pragma warning disable IDE0058
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
#pragma warning restore IDE0058
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

await app.RunAsync();
