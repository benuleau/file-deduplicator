using System.Reflection;
using file_deduplicator.Services;
using Spectre.Console;

AnsiConsole.MarkupLineInterpolated($"[blue]File Deduplicator[/]");

var version = Assembly
    .GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
    ?.InformationalVersion;

AnsiConsole.MarkupLineInterpolated($"[grey]Version: {version ?? "N/A"}[/]");

const string currentDirectoryOption = "Current Directory";
const string differentDirectoryOption = "Different Directory";

var directoryOption = AnsiConsole.Prompt(
    new SelectionPrompt<string>()
        .Title(@"
Search [blue]current[/] or [blue]different[/] directory?
Use ↑ and ↓ to change selection and hit [green]<Enter>[/] to confirm."
        )
        .AddChoices(currentDirectoryOption, differentDirectoryOption)
);

var directory = directoryOption switch
{
    currentDirectoryOption => Environment.CurrentDirectory,
    differentDirectoryOption => AnsiConsole.Ask<string>("Enter directory to search:"),
    _ => throw new InvalidOperationException(nameof(directoryOption)),
};

// Windows interprets paths that end with ":" to mean "switch to the last folder the user visited
// on this drive." instead of "switch to the root directory of this drive" like the user might expect.
// This appends "\" to paths that end with ":" to search from the root directory.
if (directory.EndsWith(':'))
{
    directory = $"{directory}\\";
}

AnsiConsole.MarkupLineInterpolated($"[green]Searching[/] {directory}");
AnsiConsole.Status().Spinner(Spinner.Known.Aesthetic);

const string includeInaccessibleOption = "List inaccessible paths with output?";
const string includeHiddenOption = "Include hidden files?";
const string includeSystemOption = "Include system files?";

var specialInclusionsSelections = AnsiConsole.Prompt(
    new MultiSelectionPrompt<string>()
        .Title("Please select search parameters:")
        .AddChoices(includeInaccessibleOption)
        .AddChoiceGroup("Special file inclusions", [includeHiddenOption, includeSystemOption])
        .NotRequired()
);

var extensionEnumerator = new ExtensionEnumerator();
var extensionEnumerationResult = ExtensionEnumerator.GetExtensions(
    rootPath: directory,
    listInaccessible: specialInclusionsSelections.Any(s => s.Equals(includeInaccessibleOption)),
    includeHidden: specialInclusionsSelections.Any(s => s.Equals(includeHiddenOption)),
    includeSystem: specialInclusionsSelections.Any(s => s.Equals(includeSystemOption))
);

// var files = Directory.GetFiles(
//     path: directory,
//     searchPattern: "*",
//     enumerationOptions: new EnumerationOptions()
//     {
//         RecurseSubdirectories = true,
//         IgnoreInaccessible = true,
//     });

// var extensions = files
//     .Select(f => Path.GetExtension(f))
//     .GroupBy(e => e)
//     .OrderByDescending(g => g.Count())
//     .Select(g => new { Extension = g.First(), Count = g.Count() });

if (extensionEnumerationResult.Extensions.Any())
{
    var table = new Table()
        .AddColumns("Extension", "Count")
        .RoundedBorder()
        .BorderColor(Color.Grey)
        .Title("[green]Distinct File Extensions[/]");

    foreach (var extension in extensionEnumerationResult.Extensions)
    {
        table.AddRow(
            string.IsNullOrEmpty(extension.Name) ? "(empty)" : extension.Name,
            extension.Count.ToString("n0"));
    }

    AnsiConsole.Write(table);
}
else
{
    AnsiConsole.WriteLine("No extensions loaded.");
}

AnsiConsole.WriteLine();

if (extensionEnumerationResult.InaccessiblePaths.Any())
{
    var table = new Table()
        .AddColumns("Path", "Reason")
        .RoundedBorder()
        .BorderColor(Color.Grey)
        .Title("[red]Inaccessible paths[/]");

    foreach (var inaccessiblePath in extensionEnumerationResult.InaccessiblePaths)
    {
        table.AddRow(
            inaccessiblePath.Path,
            inaccessiblePath.Reason
        );
    }

    AnsiConsole.Write(table);
    AnsiConsole.WriteLine();
}

var searchTime = extensionEnumerationResult.SearchDuration > 10_000
    ? extensionEnumerationResult.SearchDuration / 1000
    : extensionEnumerationResult.SearchDuration;
var searchTimeUnit = extensionEnumerationResult.SearchDuration > 10_000
    ? "s"
    : "ms";

AnsiConsole.MarkupLineInterpolated($"[grey]Loaded {extensionEnumerationResult.Extensions.Count()} extensions in {searchTime}{searchTimeUnit}[/]");