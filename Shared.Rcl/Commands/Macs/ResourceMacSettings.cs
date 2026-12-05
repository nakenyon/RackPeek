using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Macs;

public class ResourceMacSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;

    [CommandArgument(1, "<mac>")] public string Mac { get; set; } = default!;
}
