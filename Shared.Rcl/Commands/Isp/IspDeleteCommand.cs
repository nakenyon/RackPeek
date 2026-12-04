using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Isp;

public class IspNameSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;
}

public class IspDeleteCommand(IServiceProvider provider)
    : AsyncCommand<IspNameSettings> {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        IspNameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        IDeleteResourceUseCase<RackPeek.Domain.Resources.Isps.Isp> useCase = scope.ServiceProvider
            .GetRequiredService<IDeleteResourceUseCase<RackPeek.Domain.Resources.Isps.Isp>>();

        await useCase.ExecuteAsync(settings.Name);

        AnsiConsole.MarkupLine($"[green]ISP '{settings.Name}' deleted.[/]");
        return 0;
    }
}
