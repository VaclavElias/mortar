namespace Mortar.Infrastructure.AzureDevOps;

/// <summary>
/// The <c>AzureDevOps</c> section of configuration: the trial's link of one Mortar project to sprints of Azure
/// DevOps, for one user. All of it is kept in user secrets or the Key Vault and none of it in
/// <c>appsettings.json</c>: the names are an organisation's and the token is a secret.
/// </summary>
public sealed class AzureDevOpsOptions
{
    public const string SectionName = "AzureDevOps";

    /// <summary>
    /// Where Azure DevOps is: the service, unless a server of one's own is named.
    /// </summary>
    public string Address { get; set; } = "https://dev.azure.com";

    /// <summary>
    /// The organisation, as in <c>https://dev.azure.com/{organisation}</c>.
    /// </summary>
    public string Organisation { get; set; } = "";

    public string Project { get; set; } = "";

    /// <summary>
    /// A personal access token that may read work items.
    /// </summary>
    public string Token { get; set; } = "";

    /// <summary>
    /// The sprints to read, by name, such as "Sprint 12", or by their whole iteration path.
    /// </summary>
    public IList<string> Sprints { get; } = [];

    /// <summary>
    /// The Mortar project that shows the sprints.
    /// </summary>
    public int MortarProjectId { get; set; }

    /// <summary>
    /// The Mortar user the sprints are read for, and the only one who sees them.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Whether everything is there that a reading needs.
    /// </summary>
    public bool IsComplete => Organisation.Length > 0 && Project.Length > 0 && Token.Length > 0 && Sprints.Count > 0 && MortarProjectId > 0 && UserId > 0;
}