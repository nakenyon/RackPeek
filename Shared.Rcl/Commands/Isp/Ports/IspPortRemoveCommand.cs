using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RackPeek.Domain.UseCases.Ports;
using Spectre.Console;
using Spectre.Console.Cli;
using IspUnit = RackPeek.Domain.Resources.Isps.Isp;

namespace Shared.Rcl.Commands.Isp.Ports;

public class IspPortRemoveSettings : IspNameSettings {
    [CommandOption("--index <INDEX>")]
    [Description("The index of the port to remove.")]
    public int Index { get; set; }
}

public class IspPortRemoveCommand(IServiceProvider sp)
    : AsyncCommand<IspPortRemoveSettings> {
    public override async Task<int> ExecuteAsync(CommandContext context, IspPortRemoveSettings settings, CancellationToken cancellationToken) {
        using IServiceScope scope = sp.CreateScope();
        IRemovePortUseCase<IspUnit> useCase = scope.ServiceProvider.GetRequiredService<IRemovePortUseCase<IspUnit>>();

        await useCase.ExecuteAsync(settings.Name, settings.Index);

        AnsiConsole.MarkupLine($"[green]Port #{settings.Index} removed from ISP '{settings.Name}'.[/]");
        return 0;
    }
}
