using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources;
using RackPeek.Domain.UseCases.Ips;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Ips;

public class IpRemoveCommand<T>(IServiceProvider serviceProvider)
    : AsyncCommand<ResourceIpSettings>
    where T : Resource {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        ResourceIpSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IRemoveIpUseCase<T> useCase = scope.ServiceProvider.GetRequiredService<IRemoveIpUseCase<T>>();

        await useCase.ExecuteAsync(settings.Name, settings.Ip);

        AnsiConsole.MarkupLine($"[green]IP '{settings.Ip.EscapeMarkup()}' removed from '{settings.Name.EscapeMarkup()}'.[/]");
        return 0;
    }
}
