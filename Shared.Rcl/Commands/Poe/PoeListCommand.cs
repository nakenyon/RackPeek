using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Connections;
using RackPeek.Domain.Resources.SubResources;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Poe;

public class PoeListSettings : CommandSettings {
    [CommandArgument(0, "[name]")]
    [Description("Only links that this resource supplies or draws power through.")]
    public string? Name { get; set; }
}

public class PoeListCommand(IServiceProvider serviceProvider) : AsyncCommand<PoeListSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        PoeListSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IGetPoeLinksUseCase useCase = scope.ServiceProvider.GetRequiredService<IGetPoeLinksUseCase>();

        IReadOnlyList<PoeLink> links = await useCase.ExecuteAsync(settings.Name);

        if (links.Count == 0) {
            AnsiConsole.MarkupLine(string.IsNullOrWhiteSpace(settings.Name)
                ? "[yellow]No PoE links found.[/]"
                : $"[yellow]No PoE links found for '{settings.Name.EscapeMarkup()}'.[/]");
            return 0;
        }

        Table table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Supplied by")
            .AddColumn("Port")
            .AddColumn("PoE")
            .AddColumn("Powers")
            .AddColumn("Port");

        foreach (PoeLink link in links)
            table.AddRow(
                link.Source.Resource.EscapeMarkup(),
                Format(link.Source),
                PoeClass.Display(link.PoeClass).EscapeMarkup(),
                link.Powered.Resource.EscapeMarkup(),
                Format(link.Powered));

        AnsiConsole.Write(table);
        return 0;
    }

    private static string Format(PortReference port) =>
        string.Create(CultureInfo.InvariantCulture, $"{port.PortGroup}:{port.PortIndex}");
}
