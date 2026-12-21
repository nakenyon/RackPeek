using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;
using CameraUnit = RackPeek.Domain.Resources.Cameras.Camera;

namespace Shared.Rcl.Commands.Cameras.Ports;

public class CameraPortUpdateSettings : CameraNameSettings {
    [CommandOption("--index <INDEX>")]
    [Description("The index of the port to update.")]
    public int Index { get; set; }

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

public class CameraPortUpdateCommand(IServiceProvider sp)
    : AsyncCommand<CameraPortUpdateSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, CameraPortUpdateSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IUpdatePortUseCase<CameraUnit> useCase = scope.ServiceProvider.GetRequiredService<IUpdatePortUseCase<CameraUnit>>();

        await useCase.ExecuteAsync(settings.Name, settings.Index, settings.Type, settings.Speed, settings.Count);

        AnsiConsole.MarkupLine($"[green]Port #{settings.Index} updated on Camera '{settings.Name}'.[/]");
        return 0;
    }
}
