using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Labels;
using Spectre.Console;
using Spectre.Console.Cli;
using CameraUnit = RackPeek.Domain.Resources.Cameras.Camera;

namespace Shared.Rcl.Commands.Cameras.Labels;

public class CameraLabelAddSettings : CameraNameSettings {
    [CommandOption("--key <KEY>")] public string Key { get; set; } = default!;
    [CommandOption("--value <VALUE>")] public string Value { get; set; } = default!;
}

public class CameraLabelAddCommand(IServiceProvider serviceProvider) : AsyncCommand<CameraLabelAddSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, CameraLabelAddSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IAddLabelUseCase<CameraUnit> useCase = scope.ServiceProvider.GetRequiredService<IAddLabelUseCase<CameraUnit>>();
        await useCase.ExecuteAsync(settings.Name, settings.Key, settings.Value);
        AnsiConsole.MarkupLine($"[green]Label '{settings.Key}' added to '{settings.Name}'.[/]");
        return 0;
    }
}
