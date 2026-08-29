# Safe public-observation workflows

OpenMSA can carry observations collected from public web registries. The workflow rule format is intentionally small and data-only so clients can share safe field-matching instructions without distributing executable browser scripts.

## Security invariants

- A start address must use HTTPS and its host must appear in `allowedHosts`.
- Rules may identify ordinary typed inputs, but never CAPTCHA, OTP, password, or passcode inputs.
- `humanRequired` means a person completes the website's challenge in the normal browser UI. Clients must not solve, bypass, intercept, or replay the challenge.
- A rule grants no data access by itself. OpenMSA authentication, policy evaluation, resource validation, and audit still apply to every stored observation.
- A collector should isolate each request: validation, navigation, extraction, or upload failure for one item must be recorded and must not stop later queued items.

## Suggested collection flow

1. Check a governed cache for a fresh, authorized observation.
2. If absent, validate the workflow rule and open its HTTPS start address.
3. Fill only declared ordinary input fields.
4. Let the user complete any human challenge and submit the search.
5. Extract public fields, retain source URI and capture time, and validate the observation.
6. Store through the normal OpenMSA gateway; never write directly to a managed-space folder.

See [`spec/observation-workflow.schema.json`](../spec/observation-workflow.schema.json) and the [example rule](../spec/examples/observation-workflow.json).

## Starter work for new contributors

Good first extensions include a JSON deserializer with schema validation, an allow-listed navigation policy, a queue runner with per-item failure isolation, and conformance tests for additional non-sensitive public registries. Keep adapters site-specific and keep the core model independent of any browser engine.
