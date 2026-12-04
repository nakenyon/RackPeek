using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources;
using RackPeek.Domain.UseCases.Ips;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Ips;

public class IpAddCommand<T>(IServiceProvider serviceProvider)
    : AsyncCommand<ResourceIpAddSettings>
    where T : Resource {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        ResourceIpAddSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IAddIpUseCase<T> useCase = scope.ServiceProvider.GetRequiredService<IAddIpUseCase<T>>();

        await useCase.ExecuteAsync(settings.Name, settings.Ip, settings.Primary);

        AnsiConsole.MarkupLine($"[green]IP '{settings.Ip.EscapeMarkup()}' added to '{settings.Name.EscapeMarkup()}'.[/]");
        return 0;
    }
}
