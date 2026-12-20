using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Isps;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Isp;

public class IspGetByNameCommand(IServiceProvider provider)
    : AsyncCommand<IspNameSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        IspNameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        DescribeIspUseCase useCase = scope.ServiceProvider.GetRequiredService<DescribeIspUseCase>();

        IspDescription isp = await useCase.ExecuteAsync(settings.Name);

        AnsiConsole.MarkupLine(
            $"[green]{isp.Name}[/]  Plan: {isp.Plan ?? "Unknown"}, Down: {isp.DownloadMbps?.ToString(CultureInfo.InvariantCulture) ?? "Unknown"} Mbps, Up: {isp.UploadMbps?.ToString(CultureInfo.InvariantCulture) ?? "Unknown"} Mbps");

        return 0;
    }
}
