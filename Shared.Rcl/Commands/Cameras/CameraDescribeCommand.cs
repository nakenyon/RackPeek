using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.Resources.Cameras;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Cameras;

public class CameraDescribeCommand(IServiceProvider provider)
    : AsyncCommand<CameraNameSettings> {
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CameraNameSettings settings,
        CancellationToken cancellationToken) {
        using IServiceScope scope = provider.CreateScope();
        DescribeCameraUseCase useCase = scope.ServiceProvider.GetRequiredService<DescribeCameraUseCase>();

        CameraDescription camera = await useCase.ExecuteAsync(settings.Name);

        Grid grid = new Grid()
            .AddColumn()
            .AddColumn();

        grid.AddRow("Name:", camera.Name.EscapeMarkup());
        grid.AddRow("Model:", (camera.Model ?? "Unknown").EscapeMarkup());
        grid.AddRow("Resolution:", (camera.Resolution ?? "Unknown").EscapeMarkup());
        grid.AddRow("Ports:", camera.PortSummary.EscapeMarkup());

        if (camera.Labels.Count > 0)
            grid.AddRow("Labels:", string.Join(", ", camera.Labels.Select(kvp => $"{kvp.Key.EscapeMarkup()}: {kvp.Value.EscapeMarkup()}")));

        AnsiConsole.Write(new Panel(grid).Header("Camera").Border(BoxBorder.Rounded));

        return 0;
    }
}
