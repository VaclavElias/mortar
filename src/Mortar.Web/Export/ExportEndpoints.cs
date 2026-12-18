using System.Text;
using Microsoft.AspNetCore.Components.Authorization;

namespace Mortar.Web.Export;

/// <summary>
/// The download of the user's items, which a component cannot give: a file is a response of its own.
/// </summary>
internal static class ExportEndpoints
{
    /// <summary>
    /// The address of the download, for a link.
    /// </summary>
    internal const string ItemsPath = "account/export";

    internal static void MapExportEndpoints(this WebApplication app) =>
        app.MapGet("/" + ItemsPath, async (HttpContext httpContext, AuthenticationStateProvider stateProvider, ItemTransferService transferService, TimeProvider timeProvider, CancellationToken token) =>
        {
            // The services ask the state provider who is signed in. For a page the framework tells it;
            // for an endpoint nobody does.
            if (stateProvider is IHostEnvironmentAuthenticationStateProvider hostProvider)
            {
                hostProvider.SetAuthenticationState(Task.FromResult(new AuthenticationState(httpContext.User)));
            }

            var csv = await transferService.GetCsvAsync(token);

            // The byte order mark tells a spreadsheet that the file is UTF-8.
            byte[] file = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv)];

            return Results.File(file, "text/csv", $"mortar-items-{timeProvider.GetUtcNow():yyyy-MM-dd}.csv");
        }).RequireAuthorization();
}