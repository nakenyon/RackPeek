using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Cameras;
using RackPeek.Domain.UseCases;
using Spectre.Console;
using Spectre.Console.Cli;
using CameraResource = RackPeek.Domain.Resources.Cameras.Camera;

namespace Shared.Rcl.Commands.Cameras.Rename;

public class CameraRenameSettings : CameraNameSettings {
    [CommandArgument(1, "<new-name>")]
    public string NewName { get; set; } = default!;
}

public class CameraRenameCommand(
    IServiceProvider serviceProvider
) : AsyncCommand<CameraRenameSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CameraRenameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IRenameResourceUseCase<CameraResource> renameUseCase = scope.ServiceProvider.GetRequiredService<IRenameResourceUseCase<CameraResource>>();

        await renameUseCase.ExecuteAsync(settings.Name, settings.NewName);

        AnsiConsole.MarkupLine($"[green]Camera '{settings.Name}' renamed to '{settings.NewName}'.[/]");
        return 0;
    }
}
