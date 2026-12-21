namespace NServiceBus.SagaAudit.Tests;

using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

static partial class PublishWarnings
{
    // The referenced Core alpha reports these; remove with the Core alpha that contains Particular/NServiceBus#8115.
    static readonly string[] KnownCoreWarningCodes = ["IL2057"];

    public static void AssertNoWarnings(string output) =>
        Assert.That(FindWarnings(output), Is.Empty, "The publish emitted IL warnings.");

    public static string[] FindWarnings(string output) => [.. Find(output, WarningCode()).Where(line => !IsKnownCoreWarning(line))];

    public static void AssertNoSagaAuditWarnings(string output) =>
        Assert.That(FindSagaAuditWarnings(output), Is.Empty, "NServiceBus.SagaAudit emitted trim or Native AOT warnings.");

    public static string[] FindSagaAuditWarnings(string output) => Find(output, SagaAuditWarning());

    public static string[] FindConsumerWarnings(string output, string[] projectDirectories, params string[] warningCodes) =>
        [.. Lines(output).Where(line =>
        {
            var file = WarningFilePath().Match(line);
            var warning = WarningCode().Match(line);
            return file.Success && warning.Success && warningCodes.Contains(warning.Groups["code"].Value, StringComparer.OrdinalIgnoreCase)
                && projectDirectories.Any(directory => IsInDirectory(file.Groups["path"].Value, directory));
        }).Distinct()];

    static bool IsKnownCoreWarning(string line) =>
        CoreWarning().IsMatch(line) && !SagaAuditWarning().IsMatch(line)
        && KnownCoreWarningCodes.Contains(WarningCode().Match(line).Groups["code"].Value, StringComparer.OrdinalIgnoreCase);

    static bool IsInDirectory(string path, string directory)
    {
        var comparison = directory.Contains('\\') ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return NormalizePath(path).StartsWith(NormalizePath(directory).TrimEnd('/') + "/", comparison);
    }

    static string[] Find(string output, Regex warning) => [.. Lines(output).Where(line => warning.IsMatch(line)).Distinct()];

    static string[] Lines(string output) => output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    // On macOS the compiler can resolve the /var symlink in a temporary project path.
    static string NormalizePath(string path) =>
        path.StartsWith("/private/var/", StringComparison.Ordinal) ? path["/private".Length..] : path.Replace('\\', '/');

    [GeneratedRegex(@"warning (?<code>IL\d{4}):", RegexOptions.IgnoreCase)]
    private static partial Regex WarningCode();

    [GeneratedRegex(@"^\s*(?<path>.+?)\(\d+(,\d+)*\): ")]
    private static partial Regex WarningFilePath();

    // ILLink can report a Core member without a source location or attribute it to a source package.
    [GeneratedRegex("""
        (?:
            (?:\bNServiceBus\.Core(?:[/\\]|\.dll\b)|fastexpressioncompiler\.internal\.src|particular\.licensing\.sources)
            .*? warning\s IL[23]\d{3}:
          | ^\s* (?:NServiceBus\.|FastExpressionCompiler\.|Particular\.Licensing\.) .*? :\s*
            (?:(?:Trim|AOT)\s analysis\s)? warning\s IL[23]\d{3}:
          | warning\s IL[23]\d{3}: \s* (?:(?:Method|Field|Type)\s+'?)?
            (?:NServiceBus\.|FastExpressionCompiler\.|Particular\.Licensing\.|Assembly\s 'NServiceBus\.Core')
        )
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex CoreWarning();

    // Covers the component's source paths, locally and as /_/src/... in CI, and its types when ILLink reports no location.
    [GeneratedRegex("""
        (?:
            (?:[/\\]src[/\\]NServiceBus\.SagaAudit[/\\]|\bNServiceBus\.SagaAudit\.dll\b)
            .*? warning\s IL[23]\d{3}:
          | ^\s* (?:NServiceBus\.SagaAudit\b|NServiceBus\.Features\.SagaAuditFeature\b|NServiceBus\.SagaAuditConfigurationExtensions\b|ServiceControl\.EndpointPlugin\.) .*? :\s*
            (?:(?:Trim|AOT)\s analysis\s)? warning\s IL[23]\d{3}:
          | warning\s IL[23]\d{3}: \s* (?:(?:Method|Field|Type)\s+'?)?
            (?:NServiceBus\.SagaAudit\b|NServiceBus\.Features\.SagaAuditFeature\b|NServiceBus\.SagaAuditConfigurationExtensions\b|ServiceControl\.EndpointPlugin\.|Assembly\s 'NServiceBus\.SagaAudit')
        )
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex SagaAuditWarning();
}
