using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources;
using RackPeek.Domain.UseCases.Macs;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Macs;

public class MacAddCommand<T>(IServiceProvider serviceProvider)
    : AsyncCommand<ResourceMacSettings>
    where T : Resource {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        ResourceMacSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IAddMacUseCase<T> useCase = scope.ServiceProvider.GetRequiredService<IAddMacUseCase<T>>();

        await useCase.ExecuteAsync(settings.Name, settings.Mac);

        AnsiConsole.MarkupLine($"[green]MAC '{settings.Mac.EscapeMarkup()}' added to '{settings.Name.EscapeMarkup()}'.[/]");
        return 0;
    }
}
