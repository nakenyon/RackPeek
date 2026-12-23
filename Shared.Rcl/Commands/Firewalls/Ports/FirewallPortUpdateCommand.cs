using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Firewalls;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Firewalls.Ports;

public class FirewallPortUpdateSettings : FirewallNameSettings {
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

public class FirewallPortUpdateCommand(IServiceProvider sp)
    : AsyncCommand<FirewallPortUpdateSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, FirewallPortUpdateSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IUpdatePortUseCase<Firewall> useCase = scope.ServiceProvider.GetRequiredService<IUpdatePortUseCase<Firewall>>();

        await useCase.ExecuteAsync(settings.Name, settings.Index, settings.Type, settings.Speed, settings.Count, settings.Poe, settings.GroupName, settings.PoePorts);

        AnsiConsole.MarkupLine($"[green]Port {settings.Index} updated on firewall '{settings.Name}'.[/]");
        return 0;
    }
}
