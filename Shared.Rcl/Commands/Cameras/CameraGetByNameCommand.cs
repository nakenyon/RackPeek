using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Cameras;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Cameras;

public class CameraGetByNameCommand(IServiceProvider provider)
    : AsyncCommand<CameraNameSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CameraNameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        DescribeCameraUseCase useCase = scope.ServiceProvider.GetRequiredService<DescribeCameraUseCase>();

        CameraDescription camera = await useCase.ExecuteAsync(settings.Name);

        AnsiConsole.MarkupLine(
            $"[green]{camera.Name.EscapeMarkup()}[/]  Model: {(camera.Model ?? "Unknown").EscapeMarkup()}, Resolution: {(camera.Resolution ?? "Unknown").EscapeMarkup()}");

        return 0;
    }
}
