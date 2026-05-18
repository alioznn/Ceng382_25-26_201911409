using Catering.MvcClient.Infrastructure;
using Catering.MvcClient.Options;
using Catering.MvcClient.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.Configure<WebApiOptions>(builder.Configuration.GetSection(WebApiOptions.SectionName));
builder.Services.AddHttpContextAccessor();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddTransient<JwtBearerSessionHandler>();
builder.Services.AddHttpClient<ICateringApiClient, CateringApiClient>((sp, http) =>
{
    var baseUrl = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<WebApiOptions>>().Value.BaseAddress;
    if (string.IsNullOrWhiteSpace(baseUrl))
        baseUrl = "https://localhost:7136/";
    if (!baseUrl.EndsWith('/'))
        baseUrl += "/";
    http.BaseAddress = new Uri(baseUrl);
    http.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<JwtBearerSessionHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
