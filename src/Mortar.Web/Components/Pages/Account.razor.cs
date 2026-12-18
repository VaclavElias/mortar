using Microsoft.AspNetCore.Components.Forms;
using Mortar.Web.Authentication;
using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The signed-in user's account: who they are signed in as, their items as a file, out and in again, and the
/// danger zone, where they delete everything they made or the account itself. Each deletion is asked about first.
/// </summary>
public partial class Account(AccountService accountService, ItemTransferService transferService, NavigationManager navigation) : CancellableComponent
{
    private const string CannotDelete = "The demo is read only: nothing can be deleted";
    private const long MaxFileSize = 10 * 1024 * 1024;
    private const int ShownProblems = 10;

    private Deletion? _asking;
    private bool _isDataDeleted;
    private ImportResult? _import;
    private bool _isImporting;
    private int _imports;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    private void Ask(Deletion deletion)
    {
        _asking = deletion;
        _isDataDeleted = false;
    }

    private async Task ImportAsync(InputFileChangeEventArgs args)
    {
        _isImporting = true;
        _import = await ReadAndImportAsync(args.File);

        _isImporting = false;
        _imports++;
    }

    private async Task<ImportResult> ReadAndImportAsync(IBrowserFile file)
    {
        if (file.Size > MaxFileSize) return ImportResult.Refused("The file is larger than 10 MB. Split it into several files.");

        try
        {
            await using var stream = file.OpenReadStream(MaxFileSize, DisposalToken);
            using var reader = new StreamReader(stream);

            return await transferService.ImportAsync(await reader.ReadToEndAsync(DisposalToken), DisposalToken);
        }
        catch (IOException)
        {
            return ImportResult.Refused("The file could not be read. Choose it again.");
        }
    }

    private static string ImportSummary(ImportResult import) => import switch
    {
        { Items: 0, Problems.Count: 0 } => "Nothing was imported.",
        { Items: 0 } => "Nothing was imported:",
        { Projects: 0 } => $"Imported {Count(import.Items, "item")}.",
        _ => $"Imported {Count(import.Items, "item")} and made {Count(import.Projects, "project")}."
    } + (import is { Items: > 0, Problems.Count: > 0 } ? $" {Count(import.Problems.Count, "row")} left out:" : "");

    private static string Count(int number, string noun) => number == 1 ? $"1 {noun}" : $"{number} {noun}s";

    private async Task DeleteDataAsync()
    {
        await accountService.DeleteDataAsync(DisposalToken);

        _asking = null;
        _isDataDeleted = true;
    }

    private async Task DeleteAccountAsync()
    {
        var isDeleted = await accountService.DeleteAccountAsync(DisposalToken);
        _asking = null;

        if (!isDeleted) return;

        // The page is loaded anew: the request finds no user behind the cookie, signs the browser out
        // and shows the welcome page.
        navigation.NavigateTo(AuthenticationExtensions.WelcomePath, forceLoad: true);
    }

    private enum Deletion
    {
        Data,
        Account
    }
}