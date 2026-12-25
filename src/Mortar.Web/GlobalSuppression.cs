using System.Diagnostics.CodeAnalysis;

// NDepend's issues that are accepted, each with its reason. A target is "Assembly:Type", so the suppressions
// for every project are kept in this one file. They are compiled in only with the CODE_ANALYSIS symbol,
// which Mortar.Web.csproj defines.

// A constant of one project is used by another, and the projects are always built and shipped together,
// so a changed value cannot be left behind in an assembly that was not recompiled.
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Domain:Mortar.Domain.CardArrangement", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Domain:Mortar.Domain.Item", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Domain:Mortar.Domain.Label", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Domain:Mortar.Domain.Project", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Domain:Mortar.Domain.View", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Services:Mortar.Services.DemoOptions", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Services:Mortar.Services.MortarPrincipal", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Web:Mortar.Web.Authentication.AuthenticationExtensions", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Web:Mortar.Web.Configuration.AppOptions", Justification = "The assemblies are always built and shipped together.")]
[assembly: SuppressMessage("NDepend", "ND1804:AvoidPubliclyVisibleConstantFields", Scope = "deep", Target = "Mortar.Web:Mortar.Web.Seasons.SeasonOptions", Justification = "The assemblies are always built and shipped together.")]

// An avatar's address is stored and shown as the text the provider sent, and a return address is a path on this site.
[assembly: SuppressMessage("NDepend", "ND2209:UriFieldsShouldBeOfTypeSystemUri", Scope = "deep", Target = "Mortar.Domain:Mortar.Domain.User", Justification = "The address is stored as text in a column and never parsed.")]
[assembly: SuppressMessage("NDepend", "ND2209:UriFieldsShouldBeOfTypeSystemUri", Scope = "deep", Target = "Mortar.Core:Mortar.Core.ExternalLogin", Justification = "The address is passed on as the provider sent it and never parsed.")]
[assembly: SuppressMessage("NDepend", "ND2209:UriFieldsShouldBeOfTypeSystemUri", Scope = "deep", Target = "Mortar.Web:Mortar.Web.Components.Pages.Welcome", Justification = "A return address is a path on this site, checked by LocalUrlOrInbox.")]

[assembly: SuppressMessage("NDepend", "ND1207:NonStaticClassesShouldBeInstantiatedOrTurnedToStatic", Target = "Mortar.Infrastructure:Mortar.Infrastructure.UtcDateTimeConverter", Justification = "EF Core creates it from its type, given to HaveConversion.")]

// Most of its methods are one-line overloads over three private ones, and the inbox rule stays in one place this way.
[assembly: SuppressMessage("NDepend", "ND1001:AvoidTypesWithTooManyMethods", Target = "Mortar.Services:Mortar.Services.ItemService", Justification = "One-line overloads over three workers; splitting it would spread the inbox rule.")]

// The demo's content is a long list kept apart from the service that stores it, and each item is one line of it.
// The search patterns are a rule of their own with tests of their own. So is the save of a title and its notes,
// which overwrites nothing its user has not seen. The sidebar's counts are a query of their own, which the
// database keeps out of the record they fill.
[assembly: SuppressMessage("NDepend", "ND1803:TypesThatCouldBeDeclaredAsPrivateNestedInAParentType", Target = "Mortar.Services:Mortar.Services.DemoContent", Justification = "One type per file: the content stays apart from DemoService, its only user.")]
[assembly: SuppressMessage("NDepend", "ND1803:TypesThatCouldBeDeclaredAsPrivateNestedInAParentType", Target = "Mortar.Services:Mortar.Services.ItemTextWriter", Justification = "One type per file: the rule of the save stays apart from ItemService, its only user, which is large already.")]
[assembly: SuppressMessage("NDepend", "ND1803:TypesThatCouldBeDeclaredAsPrivateNestedInAParentType", Target = "Mortar.Services:Mortar.Services.OpenCountsReader", Justification = "One type per file: the counting stays apart from ItemService, its only user, which is large already.")]
[assembly: SuppressMessage("NDepend", "ND1803:TypesThatCouldBeDeclaredAsPrivateNestedInAParentType", Target = "Mortar.Core:Mortar.Core.SearchPattern", Justification = "The tests check the patterns without a database, which a private nested type would not let them.")]
[assembly: SuppressMessage("NDepend", "ND1800:MethodsThatCouldHaveALowerVisibility", Scope = "deep", Target = "Mortar.Core:Mortar.Core.SearchQuery", Justification = "The tests check how a search is read without a database, which private members would not let them.")]
[assembly: SuppressMessage("NDepend", "ND1803:TypesThatCouldBeDeclaredAsPrivateNestedInAParentType", Target = "Mortar.Services:Mortar.Services.Csv", Justification = "The tests check the reading and the writing without a database, which a private nested type would not let them.")]
[assembly: SuppressMessage("NDepend", "ND1004:AvoidMethodsWithTooManyParameters", Scope = "deep", Target = "Mortar.Services:Mortar.Services.DemoContent", Justification = "Add takes an item on one line, its flags named; a parameter object would make the list longer.")]

// The files of Mortar.Core and of Mortar.Services are grouped in folders by area and keep each project's
// one namespace: items and projects need each other, and a namespace for each folder would be reported as a cycle.
[assembly: SuppressMessage("NDepend", "ND2105:TypesDeclaredInTheSameNamespaceShouldHaveTheirSourceFilesStoredInTheSameDirectory", Scope = "namespace", Target = "Mortar.Core:Mortar.Core", Justification = "Folders by area with one namespace, by the plan of M3: a namespace for each folder would make a cycle.")]
[assembly: SuppressMessage("NDepend", "ND2105:TypesDeclaredInTheSameNamespaceShouldHaveTheirSourceFilesStoredInTheSameDirectory", Scope = "namespace", Target = "Mortar.Services:Mortar.Services", Justification = "Folders by area with one namespace, by the plan of M3: a namespace for each folder would make a cycle.")]

// Mortar.Core holds what a page is handed and the rules of text. The services and the pages use them, and they
// are not meant to use each other, which is what the cohesion of an assembly and of a namespace counts.
[assembly: SuppressMessage("NDepend", "ND1405:AssembliesWithPoorRelationalCohesion", Scope = "module", Target = "Mortar.Core:", Justification = "Read models and rules that stand apart by design: their users are in the other projects.")]
[assembly: SuppressMessage("NDepend", "ND1406:NamespacesWithPoorRelationalCohesion", Scope = "namespace", Target = "Mortar.Core:Mortar.Core", Justification = "Read models and rules that stand apart by design: their users are in the other projects.")]