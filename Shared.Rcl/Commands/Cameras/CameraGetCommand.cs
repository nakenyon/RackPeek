using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Cameras;
using Shared.Rcl.Commands;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Cameras;

public class CameraGetCommand(IServiceProvider provider)
    : AsyncCommand {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        CameraHardwareReportUseCase useCase = scope.ServiceProvider.GetRequiredService<CameraHardwareReportUseCase>();

        CameraHardwareReport report = await useCase.ExecuteAsync();

        if (report.Cameras.Count == 0) {
            AnsiConsole.MarkupLine("[yellow]No cameras found.[/]");
            return 0;
        }

        Table table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Name")
            .AddColumn("Model")
            .AddColumn("Resolution")
            .AddColumn("IP");

        foreach (CameraHardwareRow camera in report.Cameras)
            table.AddRow(
                camera.Name.EscapeMarkup(),
                camera.Model.EscapeMarkup(),
                camera.Resolution.EscapeMarkup(),
                camera.Ip.EscapeMarkup()
            );

        AnsiConsole.Write(table);
        return 0;
    }
}
