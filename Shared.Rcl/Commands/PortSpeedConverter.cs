using System.ComponentModel;
using System.Globalization;
using RackPeek.Domain.Resources.SubResources;

namespace Shared.Rcl.Commands;

public class PortSpeedConverter : TypeConverter {
    public const string Description = "The port speed, e.g. 100M, 1G or 2.5G. A plain number is Gbps.";

    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text ? PortSpeed.Parse(text) : base.ConvertFrom(context, culture, value);
}
