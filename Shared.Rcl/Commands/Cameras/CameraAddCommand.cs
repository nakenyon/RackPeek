using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Cameras;

public class CameraAddSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;
}

public class CameraAddCommand(IServiceProvider provider)
    : AsyncCommand<CameraAddSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CameraAddSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        IAddResourceUseCase<RackPeek.Domain.Resources.Cameras.Camera> useCase = scope.ServiceProvider
            .GetRequiredService<IAddResourceUseCase<RackPeek.Domain.Resources.Cameras.Camera>>();

        await useCase.ExecuteAsync(settings.Name);

        AnsiConsole.MarkupLine($"[green]Camera '{settings.Name}' added.[/]");
        return 0;
    }
}
