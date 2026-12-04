using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Isps;
using RackPeek.Domain.UseCases;
using Spectre.Console;
using Spectre.Console.Cli;
using IspResource = RackPeek.Domain.Resources.Isps.Isp;

namespace Shared.Rcl.Commands.Isp.Rename;

public class IspRenameSettings : IspNameSettings {
    [CommandArgument(1, "<new-name>")]
    public string NewName { get; set; } = default!;
}

public class IspRenameCommand(
    IServiceProvider serviceProvider
) : AsyncCommand<IspRenameSettings> {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        IspRenameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IRenameResourceUseCase<IspResource> renameUseCase = scope.ServiceProvider.GetRequiredService<IRenameResourceUseCase<IspResource>>();

        await renameUseCase.ExecuteAsync(settings.Name, settings.NewName);

        AnsiConsole.MarkupLine($"[green]ISP '{settings.Name}' renamed to '{settings.NewName}'.[/]");
        return 0;
    }
}
