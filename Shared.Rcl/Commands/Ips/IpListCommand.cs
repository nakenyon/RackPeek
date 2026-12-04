using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources;
using RackPeek.Domain.UseCases.Ips;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Ips;

public class ResourceIpListSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;
}

public class IpListCommand<T>(IServiceProvider serviceProvider)
    : AsyncCommand<ResourceIpListSettings>
    where T : Resource {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        ResourceIpListSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IListIpsUseCase<T> useCase = scope.ServiceProvider.GetRequiredService<IListIpsUseCase<T>>();

        IReadOnlyList<string> ips = await useCase.ExecuteAsync(settings.Name);

        if (ips.Count == 0) {
            AnsiConsole.MarkupLine($"[yellow]'{settings.Name.EscapeMarkup()}' has no IP addresses.[/]");
            return 0;
        }

        for (var i = 0; i < ips.Count; i++)
            AnsiConsole.MarkupLine(i == 0 && ips.Count > 1
                ? $"{ips[i].EscapeMarkup()} (primary)"
                : ips[i].EscapeMarkup());

        return 0;
    }
}
