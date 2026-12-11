using Barrowmaze.Content;
using Barrowmaze.Core.Generation;
using Barrowmaze.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Content packs: add your own IContentPack here to extend the tables.
var content = CoreContent.CreateRegistry();
builder.Services.AddSingleton(content);
builder.Services.AddSingleton(CryptGenerator.CreateDefault(content));

await builder.Build().RunAsync();
