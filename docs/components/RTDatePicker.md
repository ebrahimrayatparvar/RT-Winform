# RTDatePicker
Combines RTDateEdit with a modal month calendar. Nullable Value stores a Gregorian DateTime; the selected date follows the global display calendar. Use ValueChanged to observe changes. Custom popup placement and time editing are pending.
```csharp
var picker = new RTDatePicker { Value = DateTime.Today };
```