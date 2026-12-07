using Mortar.Web.Authentication;
using Mortar.Web.Components;
using Mortar.Web.Components.Shared;
using Mortar.Web.Configuration;
using Mortar.Web.Seasons;

var builder = WebApplication.CreateBuilder(args);

// The vault comes first, so every registration below can read its secrets from configuration.
builder.AddKeyVault();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.AddMortarAuthentication();

var connectionString = builder.Configuration.GetConnectionString("Mortar")
    ?? throw new InvalidOperationException("The connection string 'ConnectionStrings:Mortar' is missing. Set it in appsettings.Development.json, in user secrets or in the environment.");

builder.Services.AddMortarServices(connectionString);
builder.Services.AddScoped<LabelDrag>();
builder.Services.Configure<SeasonOptions>(builder.Configuration.GetSection(SeasonOptions.SectionName));
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.SectionName));

var demoSection = builder.Configuration.GetSection(DemoOptions.SectionName);
builder.Services.Configure<DemoOptions>(demoSection);

if (demoSection.GetValue<bool>(nameof(DemoOptions.Enabled)))
{
    builder.Services.AddHostedService<DemoBuilder>();
}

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

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapAuthenticationEndpoints();

app.Run();