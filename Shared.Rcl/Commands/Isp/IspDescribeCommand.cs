using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Isps;
using Shared.Rcl.Commands;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Isp;

public class IspDescribeCommand(IServiceProvider provider)
    : AsyncCommand<IspNameSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        IspNameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        DescribeIspUseCase useCase = scope.ServiceProvider.GetRequiredService<DescribeIspUseCase>();

        IspDescription isp = await useCase.ExecuteAsync(settings.Name);

        Grid grid = new Grid()
            .AddColumn()
            .AddColumn();

        grid.AddRow("Name:", isp.Name.EscapeMarkup());
        grid.AddRow("Plan:", (isp.Plan ?? "Unknown").EscapeMarkup());
        grid.AddRow("Download (Mbps):", isp.DownloadMbps?.ToString(CultureInfo.InvariantCulture) ?? "Unknown");
        grid.AddRow("Upload (Mbps):", isp.UploadMbps?.ToString(CultureInfo.InvariantCulture) ?? "Unknown");
        grid.AddRow("Ports:", isp.PortSummary.EscapeMarkup());

        if (isp.Labels.Count > 0)
            grid.AddRow("Labels:", string.Join(", ", isp.Labels.Select(kvp => $"{kvp.Key.EscapeMarkup()}: {kvp.Value.EscapeMarkup()}")));

        AnsiConsole.Write(new Panel(grid).Header("ISP").Border(BoxBorder.Rounded));

        return 0;
    }
}
