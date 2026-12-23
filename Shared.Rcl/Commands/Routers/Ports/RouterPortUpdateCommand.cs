using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Routers;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Routers.Ports;

public class RouterPortUpdateSettings : RouterNameSettings {
    [CommandOption("--index <INDEX>")] public int Index { get; set; }
    [CommandOption("--type")] public string? Type { get; set; }
    [CommandOption("--speed")]
    [Description(PortSpeedConverter.Description)]
    [TypeConverter(typeof(PortSpeedConverter))]
    public double? Speed { get; set; }
    [CommandOption("--count")] public int? Count { get; set; }

    [CommandOption("--poe")]
    [Description("The PoE class the ports can supply: poe, poe+, poe++, passive, or none to clear.")]
    public string? Poe { get; set; }

    [CommandOption("--name <NAME>")]
    [Description("What the device calls these ports, e.g. Uplink or WAN. An empty value clears it.")]
    public string? GroupName { get; set; }

    [CommandOption("--poe-ports <PORTS>")]
    [Description("Which ports supply PoE, by number: 2, 1,3-4, or all (the default).")]
    public string? PoePorts { get; set; }
}

public class RouterPortUpdateCommand(IServiceProvider sp)
    : AsyncCommand<RouterPortUpdateSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, RouterPortUpdateSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IUpdatePortUseCase<Router> useCase = scope.ServiceProvider.GetRequiredService<IUpdatePortUseCase<Router>>();

        await useCase.ExecuteAsync(settings.Name, settings.Index, settings.Type, settings.Speed, settings.Count, settings.Poe, settings.GroupName, settings.PoePorts);

        AnsiConsole.MarkupLine($"[green]Port {settings.Index} updated on router '{settings.Name}'.[/]");
        return 0;
    }
}
