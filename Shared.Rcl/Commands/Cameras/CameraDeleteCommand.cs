using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Cameras;

public class CameraNameSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;
}

public class CameraDeleteCommand(IServiceProvider provider)
    : AsyncCommand<CameraNameSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CameraNameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        IDeleteResourceUseCase<RackPeek.Domain.Resources.Cameras.Camera> useCase = scope.ServiceProvider
            .GetRequiredService<IDeleteResourceUseCase<RackPeek.Domain.Resources.Cameras.Camera>>();

        await useCase.ExecuteAsync(settings.Name);

        AnsiConsole.MarkupLine($"[green]Camera '{settings.Name}' deleted.[/]");
        return 0;
    }
}
