using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Servers.Nics;

public class ServerNicUpdateSettings : ServerNameSettings {
    [CommandOption("--index <INDEX>")] public int Index { get; set; }

    [CommandOption("--type <TYPE>")] public string? Type { get; set; }

    [CommandOption("--speed <SPEED>")]
    [Description(PortSpeedConverter.Description)]
    [TypeConverter(typeof(PortSpeedConverter))]
    public double Speed { get; set; }

    [CommandOption("--ports <PORTS>")] public int Ports { get; set; }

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

public class ServerNicUpdateCommand(IServiceProvider serviceProvider)
    : AsyncCommand<ServerNicUpdateSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        ServerNicUpdateSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IUpdatePortUseCase<Server> useCase = scope.ServiceProvider.GetRequiredService<IUpdatePortUseCase<Server>>();

        await useCase.ExecuteAsync(
            settings.Name,
            settings.Index,
            settings.Type,
            settings.Speed,
            settings.Ports, settings.Poe, settings.GroupName, settings.PoePorts);

        AnsiConsole.MarkupLine($"[green]NIC {settings.Index} updated on '{settings.Name}'.[/]");
        return 0;
    }
}
