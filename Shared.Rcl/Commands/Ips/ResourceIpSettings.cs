using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Ips;

public class ResourceIpSettings : CommandSettings {
    [CommandArgument(0, "<name>")] public string Name { get; set; } = default!;

    [CommandArgument(1, "<ip>")] public string Ip { get; set; } = default!;
}

public class ResourceIpAddSettings : ResourceIpSettings {
    [CommandOption("--primary")]
    public bool Primary { get; set; }
}
