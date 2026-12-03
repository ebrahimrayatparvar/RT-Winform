# Validation provider, summary and async validation

![Concept illustration](../images/RTValidationProvider.svg)

Core validation now supports both `IRTValidator<T>` and `IRTAsyncValidator<T>`. `RTValidationRunner` merges synchronous and asynchronous results with cancellation.

`RTValidationProvider` maps issue keys to controls, sets an ErrorProvider icon, accessibility description and `RTRoundedTextEdit.Invalid`. `RTValidationSummary` shows Error/Warning/Info issues and focuses the mapped editor on double-click.

```csharp
var result = await RTValidationRunner.ValidateAsync(
    model,
    validators,
    asyncValidators,
    cancellationToken);

provider.Apply(result, fieldMap);
summary.BindFields(fieldMap);
summary.ShowResult(result);
```

`RTDataForm` exposes its generated `FieldControls` and can apply validation directly.
