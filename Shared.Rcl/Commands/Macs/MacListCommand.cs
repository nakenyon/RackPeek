using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources;
using RackPeek.Domain.UseCases.Macs;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Macs;

public class ResourceMacListSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;
}

public class MacListCommand<T>(IServiceProvider serviceProvider)
    : AsyncCommand<ResourceMacListSettings>
    where T : Resource {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        ResourceMacListSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IListMacsUseCase<T> useCase = scope.ServiceProvider.GetRequiredService<IListMacsUseCase<T>>();

        IReadOnlyList<string> macs = await useCase.ExecuteAsync(settings.Name);

        if (macs.Count == 0) {
            AnsiConsole.MarkupLine($"[yellow]'{settings.Name.EscapeMarkup()}' has no MAC addresses.[/]");
            return 0;
        }

        foreach (var mac in macs)
            AnsiConsole.MarkupLine(mac.EscapeMarkup());

        return 0;
    }
}
