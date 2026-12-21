using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;
using CameraUnit = RackPeek.Domain.Resources.Cameras.Camera;

namespace Shared.Rcl.Commands.Cameras.Ports;

public class CameraPortAddSettings : CameraNameSettings {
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

public class CameraPortAddCommand(IServiceProvider sp)
    : AsyncCommand<CameraPortAddSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, CameraPortAddSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IAddPortUseCase<CameraUnit> useCase = scope.ServiceProvider.GetRequiredService<IAddPortUseCase<CameraUnit>>();

        await useCase.ExecuteAsync(settings.Name, settings.Type, settings.Speed, settings.Count);

        AnsiConsole.MarkupLine($"[green]Port added to Camera '{settings.Name}'.[/]");
        return 0;
    }
}
