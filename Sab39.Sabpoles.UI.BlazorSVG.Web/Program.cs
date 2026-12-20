using Sab39.Sabpoles.UI.BlazorSVG;
using Sab39.Sabpoles.UI.BlazorSVG.Web.Client;
using Sab39.Sabpoles.UI.BlazorSVG.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Both modes, because which one a game runs under is decided per request rather than per build -
// see Home.razor. Registering one and rendering the other is a runtime error, so they travel
// together with their two AddInteractive*RenderMode counterparts below.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddInteractiveServerComponents();

// Reusing the client's generated list rather than generating a second one keeps the two containers
// from disagreeing about what renders what, which is a miserable class of bug.
builder.Services.AddSabpolesUI()
    .AddGameObjectViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Sab39.Sabpoles.UI.BlazorSVG.Web.Client._Imports).Assembly);

app.Run();
