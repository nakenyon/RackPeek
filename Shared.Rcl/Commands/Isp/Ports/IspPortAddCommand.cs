using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;
using IspUnit = RackPeek.Domain.Resources.Isps.Isp;

namespace Shared.Rcl.Commands.Isp.Ports;

public class IspPortAddSettings : IspNameSettings {
    [CommandOption("--type")]
    [Description("The port type (e.g., rj45, usb).")]
    public string? Type { get; set; }

    [CommandOption("--speed")]
    [Description("The port speed (e.g., 0.1, 1).")]
    public double? Speed { get; set; }

    [CommandOption("--count")]
    [Description("Number of ports of this type.")]
    public int? Count { get; set; }
}

public class IspPortAddCommand(IServiceProvider sp)
    : AsyncCommand<IspPortAddSettings> {
    protected override async Task<int> ExecuteAsync(CommandContext ctx, IspPortAddSettings s, CancellationToken ct) {
        using IServiceScope scope = sp.CreateScope();
        IAddPortUseCase<IspUnit> useCase = scope.ServiceProvider.GetRequiredService<IAddPortUseCase<IspUnit>>();

        await useCase.ExecuteAsync(s.Name, s.Type, s.Speed, s.Count);

        AnsiConsole.MarkupLine($"[green]Port added to ISP '{s.Name}'.[/]");
        return 0;
    }
}
