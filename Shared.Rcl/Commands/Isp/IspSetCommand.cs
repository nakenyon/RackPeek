using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Isps;
using Shared.Rcl.Commands.Servers;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Isp;

public class IspSetSettings : ServerNameSettings {
    [CommandOption("--plan")] public string? Plan { get; set; }
    [CommandOption("--down")] public int? DownloadMbps { get; set; }
    [CommandOption("--up")] public int? UploadMbps { get; set; }
}

public class IspSetCommand(IServiceProvider provider)
    : AsyncCommand<IspSetSettings> {
    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        IspSetSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        UpdateIspUseCase useCase = scope.ServiceProvider.GetRequiredService<UpdateIspUseCase>();

        await useCase.ExecuteAsync(settings.Name, settings.Plan, settings.DownloadMbps, settings.UploadMbps);

        AnsiConsole.MarkupLine($"[green]ISP '{settings.Name}' updated.[/]");
        return 0;
    }
}
