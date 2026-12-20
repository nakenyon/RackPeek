using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Isps;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Isp;

public class IspReportCommand(
    IServiceProvider serviceProvider
) : AsyncCommand {
    public override async Task<int> ExecuteAsync(CommandContext context, CancellationToken cancellationToken) {
        using IServiceScope scope = serviceProvider.CreateScope();
        IspHardwareReportUseCase useCase = scope.ServiceProvider.GetRequiredService<IspHardwareReportUseCase>();

        IspHardwareReport report = await useCase.ExecuteAsync();

        if (report.Isps.Count == 0) {
            AnsiConsole.MarkupLine("[yellow]No ISPs found.[/]");
            return 0;
        }

        Table table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Name")
            .AddColumn("Plan")
            .AddColumn("Down (Mbps)")
            .AddColumn("Up (Mbps)");

        foreach (IspHardwareRow u in report.Isps)
            table.AddRow(
                u.Name,
                u.Plan,
                u.DownloadMbps.ToString(CultureInfo.InvariantCulture),
                u.UploadMbps.ToString(CultureInfo.InvariantCulture)
            );

        AnsiConsole.Write(table);
        return 0;
    }
}
