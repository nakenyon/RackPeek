using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;
using CameraUnit = RackPeek.Domain.Resources.Cameras.Camera;

namespace Shared.Rcl.Commands.Cameras.Ports;

public class CameraPortRemoveSettings : CameraNameSettings {
    [CommandOption("--index <INDEX>")]
    [Description("The index of the port to remove.")]
    public int Index { get; set; }
}

public class CameraPortRemoveCommand(IServiceProvider sp)
    : AsyncCommand<CameraPortRemoveSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, CameraPortRemoveSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IRemovePortUseCase<CameraUnit> useCase = scope.ServiceProvider.GetRequiredService<IRemovePortUseCase<CameraUnit>>();

        await useCase.ExecuteAsync(settings.Name, settings.Index);

        AnsiConsole.MarkupLine($"[green]Port #{settings.Index} removed from Camera '{settings.Name}'.[/]");
        return 0;
    }
}
