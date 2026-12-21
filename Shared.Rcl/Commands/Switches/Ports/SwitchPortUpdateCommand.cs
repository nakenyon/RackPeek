using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Switches;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Switches.Ports;

public class SwitchPortUpdateSettings : SwitchNameSettings {
    [CommandOption("--index <INDEX>")] public int Index { get; set; }

    [CommandOption("--type")] public string? Type { get; set; }

    [CommandOption("--speed")] public double? Speed { get; set; }

    [CommandOption("--count")] public int? Count { get; set; }

    [CommandOption("--poe")]
    [Description("The PoE class the ports can supply: poe, poe+, poe++, passive, or none to clear.")]
    public string? Poe { get; set; }

    [CommandOption("--name <NAME>")]
    [Description("What the device calls these ports, e.g. Uplink or WAN. An empty value clears it.")]
    public string? GroupName { get; set; }
}

public class SwitchPortUpdateCommand(IServiceProvider sp)
    : AsyncCommand<SwitchPortUpdateSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, SwitchPortUpdateSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IUpdatePortUseCase<Switch> useCase = scope.ServiceProvider.GetRequiredService<IUpdatePortUseCase<Switch>>();

        await useCase.ExecuteAsync(settings.Name, settings.Index, settings.Type, settings.Speed, settings.Count, settings.Poe, settings.GroupName);

        AnsiConsole.MarkupLine($"[green]Port {settings.Index} updated on switch '{settings.Name}'.[/]");
        return 0;
    }
}
