using Sab39.Sabpoles.UI.BlazorSVG;
using Sab39.Sabpoles.UI.BlazorSVG.Web.Client;

using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Every type argument in the generated registrations is closed by the compiler, so the whole seam
// stays reflection-free. The using above is for AddGameObjectViews, whose partial declaration is in
// this project - see ViewRegistrations for why it has to be.
builder.Services.AddSabpolesUI()
    .AddGameObjectViews();

await builder.Build().RunAsync();
