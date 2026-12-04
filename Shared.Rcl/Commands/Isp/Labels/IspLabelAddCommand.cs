using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Labels;
using Spectre.Console;
using Spectre.Console.Cli;
using IspUnit = RackPeek.Domain.Resources.Isps.Isp;

namespace Shared.Rcl.Commands.Isp.Labels;

public class IspLabelAddSettings : IspNameSettings {
    [CommandOption("--key <KEY>")] public string Key { get; set; } = default!;
    [CommandOption("--value <VALUE>")] public string Value { get; set; } = default!;
}

public class IspLabelAddCommand(IServiceProvider serviceProvider) : AsyncCommand<IspLabelAddSettings> {
    protected override async Task<int> ExecuteAsync(CommandContext context, IspLabelAddSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IAddLabelUseCase<IspUnit> useCase = scope.ServiceProvider.GetRequiredService<IAddLabelUseCase<IspUnit>>();
        await useCase.ExecuteAsync(settings.Name, settings.Key, settings.Value);
        AnsiConsole.MarkupLine($"[green]Label '{settings.Key}' added to '{settings.Name}'.[/]");
        return 0;
    }
}
