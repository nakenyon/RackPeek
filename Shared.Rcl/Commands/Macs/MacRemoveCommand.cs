using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources;
using RackPeek.Domain.UseCases.Macs;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Macs;

public class MacRemoveCommand<T>(IServiceProvider serviceProvider)
    : AsyncCommand<ResourceMacSettings>
    where T : Resource {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        ResourceMacSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IRemoveMacUseCase<T> useCase = scope.ServiceProvider.GetRequiredService<IRemoveMacUseCase<T>>();

        await useCase.ExecuteAsync(settings.Name, settings.Mac);

        AnsiConsole.MarkupLine($"[green]MAC '{settings.Mac.EscapeMarkup()}' removed from '{settings.Name.EscapeMarkup()}'.[/]");
        return 0;
    }
}
