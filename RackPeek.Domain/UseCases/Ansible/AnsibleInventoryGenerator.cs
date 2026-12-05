using System.Text;
using System.Text.RegularExpressions;
using RackPeek.Domain.Resources;
using RackPeek.Domain.Resources.SystemResources;

namespace RackPeek.Domain.UseCases.Ansible;

public enum InventoryFormat {
    Ini,
    Yaml
}

public sealed record InventoryOptions {
    /// <summary>
    ///     Output format (default: INI)
    /// </summary>
    public InventoryFormat Format { get; init; } = InventoryFormat.Ini;

    /// <summary>
    ///     If set, create groups based on these tags.
    ///     Example: ["prod", "staging"] -> [prod], [staging]
    /// </summary>
    public IReadOnlyList<string> GroupByTags { get; init; } = [];

    /// <summary>
    ///     If set, create groups based on these label keys.
    ///     Example: ["env"] -> [env_prod]
    /// </summary>
    public IReadOnlyList<string> GroupByLabelKeys { get; init; } = [];

    /// <summary>
    ///     If set, emitted under [all:vars] (INI) or all.vars (YAML).
    /// </summary>
    public IDictionary<string, string> GlobalVars { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public sealed record InventoryResult(string InventoryText, IReadOnlyList<string> Warnings);

public static class AnsibleInventoryGenerator {
    public static InventoryResult ToAnsibleInventory(
        this IReadOnlyList<Resource> resources,
        InventoryOptions? options = null) {
        options ??= new InventoryOptions();

        InventoryModel model = BuildInventoryModel(resources, options);

        return options.Format switch {
            InventoryFormat.Yaml => RenderYaml(model, options),
            _ => RenderIni(model, options)
        };
    }

    private static InventoryModel BuildInventoryModel(
        IReadOnlyList<Resource> resources,
        InventoryOptions options) {
        var warnings = new List<string>();
        var hosts = new List<HostEntry>();

        foreach (Resource r in resources) {
            var address = GetAddress(r);

            if (string.IsNullOrWhiteSpace(address))
                continue;

            Dictionary<string, string> vars = BuildHostVars(r, address);
            hosts.Add(new HostEntry(r.Name, vars, r));
        }

        var groupToHosts =
            new Dictionary<string, List<HostEntry>>(StringComparer.OrdinalIgnoreCase);

        void AddToGroup(string groupName, HostEntry h) {
            if (string.IsNullOrWhiteSpace(groupName))
                return;

            groupName = SanitizeGroup(groupName);

            if (!groupToHosts.TryGetValue(groupName, out List<HostEntry>? list))
                groupToHosts[groupName] = list = new List<HostEntry>();

            if (!list.Any(x => string.Equals(x.Name, h.Name, StringComparison.OrdinalIgnoreCase)))
                list.Add(h);
        }

        foreach (HostEntry h in hosts) {
            // Tag-based groups
            var matchingTags = options.GroupByTags
                .Intersect(h.Resource.Tags ?? [])
                .ToArray();

            foreach (var tag in matchingTags)
                AddToGroup(tag, h);

            // Label-based groups
            foreach (var key in options.GroupByLabelKeys)
                if (h.Resource.Labels.TryGetValue(key, out var val)
                    && !string.IsNullOrWhiteSpace(val))
                    AddToGroup($"{key}_{val}", h);
        }

        return new InventoryModel(groupToHosts, warnings);
    }

    private static InventoryResult RenderIni(
        InventoryModel model,
        InventoryOptions options) {
        var sb = new StringBuilder();

        if (options.GlobalVars.Count > 0) {
            sb.AppendLine("[all:vars]");

            foreach (KeyValuePair<string, string> kvp in options.GlobalVars
                         .OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                sb.AppendLine($"{kvp.Key}={EscapeIniValue(kvp.Value)}");

            sb.AppendLine();
        }

        foreach (var group in model.Groups.Keys
                     .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) {
            sb.AppendLine($"[{group}]");

            foreach (HostEntry host in model.Groups[group]
                         .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)) {
                sb.Append(host.Name);

                foreach (KeyValuePair<string, string> kvp in host.Vars
                             .OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                    sb.Append($" {kvp.Key}={EscapeIniValue(kvp.Value)}");

                sb.AppendLine();
            }

            sb.AppendLine();
        }

        return new InventoryResult(sb.ToString().TrimEnd(), model.Warnings);
    }

    private static InventoryResult RenderYaml(
        InventoryModel model,
        InventoryOptions options) {
        var sb = new StringBuilder();

        sb.AppendLine("all:");

        if (options.GlobalVars.Count > 0) {
            sb.AppendLine("  vars:");
            foreach (KeyValuePair<string, string> kvp in options.GlobalVars
                         .OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                sb.AppendLine($"    {YamlKey(kvp.Key)}: {YamlValue(kvp.Value)}");
        }

        sb.AppendLine("  children:");

        foreach (var group in model.Groups.Keys
                     .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) {
            sb.AppendLine($"    {group}:");
            sb.AppendLine("      hosts:");

            foreach (HostEntry host in model.Groups[group]
                         .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)) {
                sb.AppendLine($"        {YamlKey(host.Name)}:");

                foreach (KeyValuePair<string, string> kvp in host.Vars
                             .OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                    sb.AppendLine($"          {YamlKey(kvp.Key)}: {YamlValue(kvp.Value)}");
            }
        }

        return new InventoryResult(sb.ToString().TrimEnd(), model.Warnings);
    }

    private static string? GetAddress(Resource r) {
        if (r.Labels.TryGetValue("ansible_host", out var ah) && !string.IsNullOrWhiteSpace(ah))
            return ah;

        if (r.Labels.TryGetValue("ip", out var ip) && !string.IsNullOrWhiteSpace(ip))
            return ip;

        if (r.Labels.TryGetValue("hostname", out var hn) && !string.IsNullOrWhiteSpace(hn))
            return hn;

        // A System's own address, the way the ssh and hosts exporters already read it —
        // this is what makes discovered hosts addressable without hand-adding a label.
        // Labels stay first: an explicit ansible_host must always win.
        var primary = r.Primary();
        if (!string.IsNullOrWhiteSpace(primary))
            return primary;

        return null;
    }

    private static Dictionary<string, string> BuildHostVars(Resource r, string address) {
        var vars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            ["ansible_host"] = address
        };

        foreach ((var k, var v) in r.Labels) {
            if (string.IsNullOrWhiteSpace(k) || string.IsNullOrWhiteSpace(v))
                continue;

            // Custom host variables via ansible_var_*
            if (k.StartsWith("ansible_var_", StringComparison.OrdinalIgnoreCase)) {
                var varName = k.Substring("ansible_var_".Length);
                if (!string.IsNullOrWhiteSpace(varName))
                    vars[varName] = v;
                continue;
            }

            // Standard ansible_* variables
            if (k.StartsWith("ansible_", StringComparison.OrdinalIgnoreCase))
                vars[k] = v;
        }

        return vars;
    }

    private static string SanitizeGroup(string s) {
        var sb = new StringBuilder();

        foreach (var ch in s.Trim().ToLowerInvariant())
            if (char.IsLetterOrDigit(ch) || ch == '_')
                sb.Append(ch);
            else if (ch == '-' || ch == '.' || ch == ' ')
                sb.Append('_');

        var result = sb.ToString();
        return string.IsNullOrWhiteSpace(result) ? "group" : result;
    }

    private static readonly Regex _plainInteger = new("^-?(0|[1-9][0-9]*)$", RegexOptions.Compiled);

    private static readonly Regex _dottedQuad = new("^[0-9]{1,3}(\\.[0-9]{1,3}){3}$", RegexOptions.Compiled);

    private static readonly Regex _plainKey = new("^[A-Za-z_][A-Za-z0-9_.-]*$", RegexOptions.Compiled);

    private static readonly HashSet<string> _yamlReservedWords = new(StringComparer.OrdinalIgnoreCase) {
        "y", "n", "yes", "no", "on", "off", "true", "false", "null"
    };

    /// <summary>
    ///     Plain YAML scalars are typed by their shape: a MAC address like 52:54:00:11:22:33
    ///     is read as a base-60 integer, "#prod" as a comment, "yes" as a boolean, and
    ///     "Reboot: 2am" breaks the file (#347). Only plain integers are left bare, which
    ///     is also what Ansible makes of them in the INI format, and IPv4 addresses and plain
    ///     words, which are strings either way; everything else is
    ///     quoted so it stays the string that was written.
    /// </summary>
    private static string YamlValue(string value) {
        // A dotted quad such as 10.0.0.5 is a string in both formats and so is safe bare,
        // as is a plain word like "ubuntu" or "web.example.com".
        if (_plainInteger.IsMatch(value) || _dottedQuad.IsMatch(value) || IsPlainWord(value))
            return value;

        return QuoteYaml(value);
    }

    private static bool IsPlainWord(string value) =>
        _plainKey.IsMatch(value) && !_yamlReservedWords.Contains(value);

    private static string YamlKey(string key) {
        if (IsPlainWord(key))
            return key;

        return QuoteYaml(key);
    }

    private static string QuoteYaml(string value) {
        var sb = new StringBuilder(value.Length + 2);
        sb.Append('"');
        foreach (var ch in value)
            sb.Append(ch switch {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ => ch.ToString()
            });
        sb.Append('"');
        return sb.ToString();
    }

    private static string EscapeIniValue(string value) {
        if (string.IsNullOrEmpty(value))
            return "\"\"";

        var needsQuotes = value.Any(ch =>
            char.IsWhiteSpace(ch) || ch is '"' or '\'' or '=' or '#');

        if (!needsQuotes)
            return value;

        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    private sealed record HostEntry(
        string Name,
        Dictionary<string, string> Vars,
        Resource Resource);

    private sealed record InventoryModel(
        Dictionary<string, List<HostEntry>> Groups,
        List<string> Warnings);
}
