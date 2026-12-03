# RTValidationProvider

Shared validation infrastructure for controls and models. Use `IRTValidator<T>` for model validation and `RTValidationProvider` to bind control-level rules to WinForms `ErrorProvider`. `ValidateAll` evaluates all attached rules without requiring focus changes.
