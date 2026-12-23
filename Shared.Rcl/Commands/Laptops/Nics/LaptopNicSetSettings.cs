using System.ComponentModel;
using Spectre.Console.Cli;

namespace Shared.Rcl.Commands.Laptops.Nics;

public class LaptopNicSetSettings : CommandSettings {
    [CommandArgument(0, "<Laptop>")]
    [Description("The Laptop name.")]
    public string LaptopName { get; set; } = default!;

    [CommandArgument(1, "<index>")]
    [Description("The index of the nic to update.")]
    public int Index { get; set; }

    [CommandOption("--type")]
    [Description("The nic port type e.g rj45 / sfp+")]
    public string? Type { get; set; }

    [CommandOption("--speed")]
    [Description(PortSpeedConverter.Description)]
    [TypeConverter(typeof(PortSpeedConverter))]
    public double? Speed { get; set; }

    [CommandOption("--ports")]
    [Description("The number of ports.")]
    public int? Ports { get; set; }

    [CommandOption("--poe")]
    [Description("The PoE class the ports can supply: poe, poe+, poe++, passive, or none to clear.")]
    public string? Poe { get; set; }

    [CommandOption("--name <NAME>")]
    [Description("What the device calls these ports, e.g. Uplink or WAN. An empty value clears it.")]
    public string? GroupName { get; set; }

    [CommandOption("--poe-ports <PORTS>")]
    [Description("Which ports supply PoE, by number: 2, 1,3-4, or all (the default).")]
    public string? PoePorts { get; set; }
}
