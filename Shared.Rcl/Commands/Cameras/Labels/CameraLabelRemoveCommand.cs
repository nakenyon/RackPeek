using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Labels;
using Spectre.Console;
using Spectre.Console.Cli;
using CameraUnit = RackPeek.Domain.Resources.Cameras.Camera;

namespace Shared.Rcl.Commands.Cameras.Labels;

public class CameraLabelRemoveSettings : CameraNameSettings {
    [CommandOption("--key <KEY>")] public string Key { get; set; } = default!;
}

public class CameraLabelRemoveCommand(IServiceProvider serviceProvider) : AsyncCommand<CameraLabelRemoveSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, CameraLabelRemoveSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IRemoveLabelUseCase<CameraUnit> useCase = scope.ServiceProvider.GetRequiredService<IRemoveLabelUseCase<CameraUnit>>();
        await useCase.ExecuteAsync(settings.Name, settings.Key);
        AnsiConsole.MarkupLine($"[green]Label '{settings.Key}' removed from '{settings.Name}'.[/]");
        return 0;
    }
}
