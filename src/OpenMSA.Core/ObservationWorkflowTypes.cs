namespace OpenMSA.Core;

/// <summary>
/// Describes how an interactive client may collect a public observation.
/// Rules are deliberately data-only: they contain field hints, not executable script.
/// </summary>
public sealed record ObservationWorkflowRule(
    string Id,
    string Version,
    string RecordType,
    Uri StartUri,
    IReadOnlyList<string> AllowedHosts,
    IReadOnlyList<ObservationInputRule> Inputs,
    HumanChallengeMode HumanChallengeMode);

public sealed record ObservationInputRule(
    string Name,
    IReadOnlyList<string> MatchHints,
    IReadOnlyList<string>? ExcludedHints = null);

public enum HumanChallengeMode
{
    NotPresent,
    HumanRequired
}

public sealed record ObservationWorkflowValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

public static class ObservationWorkflowRuleValidator
{
    private static readonly string[] ProtectedInputTerms = ["captcha", "otp", "password", "passcode"];

    public static ObservationWorkflowValidationResult Validate(ObservationWorkflowRule? rule)
    {
        List<string> errors = [];
        if (rule is null)
        {
            errors.Add("A workflow rule is required.");
            return new ObservationWorkflowValidationResult(errors);
        }

        RequireIdentifier(rule.Id, "Workflow id", errors);
        RequireIdentifier(rule.RecordType, "Record type", errors);

        if (string.IsNullOrWhiteSpace(rule.Version))
            errors.Add("Version is required.");

        if (!rule.StartUri.IsAbsoluteUri || !string.Equals(rule.StartUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            errors.Add("Start URI must be an absolute HTTPS URI.");

        string[] allowedHosts = rule.AllowedHosts
            .Where(host => !string.IsNullOrWhiteSpace(host))
            .Select(NormalizeHost)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (allowedHosts.Length == 0)
            errors.Add("At least one allowed host is required.");
        else if (!allowedHosts.Contains(NormalizeHost(rule.StartUri.Host), StringComparer.OrdinalIgnoreCase))
            errors.Add("The start URI host must be present in allowedHosts.");

        if (rule.Inputs.Count == 0)
            errors.Add("At least one typed input rule is required.");

        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        foreach (ObservationInputRule input in rule.Inputs)
        {
            RequireIdentifier(input.Name, "Input name", errors);
            if (!names.Add(input.Name))
                errors.Add($"Input name '{input.Name}' is duplicated.");
            if (input.MatchHints.Count == 0 || input.MatchHints.All(string.IsNullOrWhiteSpace))
                errors.Add($"Input '{input.Name}' needs at least one match hint.");

            if (input.MatchHints.Any(IsProtectedInputTerm) || IsProtectedInputTerm(input.Name))
                errors.Add($"Input '{input.Name}' targets a protected human or credential field.");
        }

        return new ObservationWorkflowValidationResult(errors);
    }

    private static void RequireIdentifier(string value, string label, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 || value.Any(ch => !(char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.')))
            errors.Add($"{label} must contain 1-128 letters, digits, '.', '-' or '_'.");
    }

    private static bool IsProtectedInputTerm(string? value)
        => ProtectedInputTerms.Any(term => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);

    private static string NormalizeHost(string host)
        => host.Trim().TrimEnd('.').ToLowerInvariant();
}
