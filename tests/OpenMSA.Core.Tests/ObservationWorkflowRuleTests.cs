namespace OpenMSA.Core.Tests;

public class ObservationWorkflowRuleTests
{
    [Fact]
    public void Accepts_https_data_only_rule_with_human_challenge()
    {
        ObservationWorkflowRule rule = ValidRule();

        ObservationWorkflowValidationResult result = ObservationWorkflowRuleValidator.Validate(rule);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Rejects_http_or_unlisted_start_host()
    {
        ObservationWorkflowRule rule = ValidRule() with
        {
            StartUri = new Uri("http://untrusted.example/search")
        };

        ObservationWorkflowValidationResult result = ObservationWorkflowRuleValidator.Validate(rule);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("HTTPS", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error => error.Contains("allowedHosts", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("captcha")]
    [InlineData("one-time-otp")]
    [InlineData("account-password")]
    public void Rejects_rules_that_target_protected_inputs(string hint)
    {
        ObservationWorkflowRule rule = ValidRule() with
        {
            Inputs = [new ObservationInputRule("identifier", [hint])]
        };

        ObservationWorkflowValidationResult result = ObservationWorkflowRuleValidator.Validate(rule);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("protected", StringComparison.Ordinal));
    }

    private static ObservationWorkflowRule ValidRule() => new(
        "public-registry-search",
        "1.0.0",
        "public-registry-record",
        new Uri("https://registry.example/search"),
        ["registry.example"],
        [new ObservationInputRule("registration-number", ["registration", "identifier"], ["captcha", "otp", "password"])],
        HumanChallengeMode.HumanRequired);
}
