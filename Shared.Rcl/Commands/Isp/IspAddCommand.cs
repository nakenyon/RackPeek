using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Isp;

public class IspAddSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;
}

public class IspAddCommand(IServiceProvider provider)
    : AsyncCommand<IspAddSettings> {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        IspAddSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        IAddResourceUseCase<RackPeek.Domain.Resources.Isps.Isp> useCase = scope.ServiceProvider
            .GetRequiredService<IAddResourceUseCase<RackPeek.Domain.Resources.Isps.Isp>>();

        await useCase.ExecuteAsync(settings.Name);

        AnsiConsole.MarkupLine($"[green]ISP '{settings.Name}' added.[/]");
        return 0;
    }
}
