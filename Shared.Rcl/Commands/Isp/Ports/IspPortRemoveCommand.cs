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
    protected override async Task<int> ExecuteAsync(CommandContext ctx, IspPortRemoveSettings s, CancellationToken ct) {
        using IServiceScope scope = sp.CreateScope();
        IRemovePortUseCase<IspUnit> useCase = scope.ServiceProvider.GetRequiredService<IRemovePortUseCase<IspUnit>>();

        await useCase.ExecuteAsync(s.Name, s.Index);

        AnsiConsole.MarkupLine($"[green]Port #{s.Index} removed from ISP '{s.Name}'.[/]");
        return 0;
    }
}
