using View.Components;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpClient("SpeakReadyAPI", client =>
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5214"));
string apiBaseUrl = builder.Configuration["ApiBaseUrl"]
?? throw new InvalidOperationException(
    "ApiBaseUrl not found in appsettings.json.");

builder.Services.AddScoped<System.Net.CookieContainer>();
builder.Services.AddScoped(sp => new HttpClient(new HttpClientHandler
{
    CookieContainer = sp.GetRequiredService<System.Net.CookieContainer>()
})
{
    BaseAddress = new Uri(apiBaseUrl)
});
builder.Services.AddScoped<View.Services.UserSession>();
var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error", createScopeForErrors: true);
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
