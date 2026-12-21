using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Cameras;
using Shared.Rcl.Commands.Servers;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Cameras;

public class CameraSetSettings : ServerNameSettings {
    [CommandOption("--model")]
    [Description("The camera model.")]
    public string? Model { get; set; }

    [CommandOption("--resolution")]
    [Description("The camera resolution (e.g., 4MP, 2560x1440, 4K).")]
    public string? Resolution { get; set; }
}

public class CameraSetCommand(IServiceProvider provider)
    : AsyncCommand<CameraSetSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CameraSetSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        UpdateCameraUseCase useCase = scope.ServiceProvider.GetRequiredService<UpdateCameraUseCase>();

        await useCase.ExecuteAsync(settings.Name, settings.Model, settings.Resolution);

        AnsiConsole.MarkupLine($"[green]Camera '{settings.Name}' updated.[/]");
        return 0;
    }
}
