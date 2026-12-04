using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Labels;
using Spectre.Console;
using Spectre.Console.Cli;
using IspUnit = RackPeek.Domain.Resources.Isps.Isp;

namespace Shared.Rcl.Commands.Isp.Labels;

public class IspLabelRemoveSettings : IspNameSettings {
    [CommandOption("--key <KEY>")] public string Key { get; set; } = default!;
}

public class IspLabelRemoveCommand(IServiceProvider serviceProvider) : AsyncCommand<IspLabelRemoveSettings> {
    protected override async Task<int> ExecuteAsync(CommandContext context, IspLabelRemoveSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IRemoveLabelUseCase<IspUnit> useCase = scope.ServiceProvider.GetRequiredService<IRemoveLabelUseCase<IspUnit>>();
        await useCase.ExecuteAsync(settings.Name, settings.Key);
        AnsiConsole.MarkupLine($"[green]Label '{settings.Key}' removed from '{settings.Name}'.[/]");
        return 0;
    }
}
