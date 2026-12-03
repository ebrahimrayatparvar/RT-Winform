using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public sealed class RTDataFormApplyingEventArgs : CancelEventArgs
{
    public object Model { get; }

    public RTDataFormApplyingEventArgs(object model)
    {
        Model = model;
    }
}

public class RTDataForm : UserControl
{
    private readonly RTLayoutControl layout = new() { Dock = DockStyle.Fill };
    private readonly Dictionary<string, (PropertyDescriptor Property, Control Editor)> fields = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, Func<PropertyDescriptor, Control>> factories = new();
    private readonly RTValidationProvider validation = new();
    private object? model;

    [DefaultValue(true)]
    public bool IncludeReadOnlyProperties { get; set; } = true;

    [DefaultValue(true)]
    public bool UseDisplayName { get; set; } = true;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Model => model;

    public event EventHandler<RTDataFormApplyingEventArgs>? Applying;
    public event EventHandler? Applied;

    [Browsable(false)]
    public IReadOnlyDictionary<string, Control> FieldControls =>
        fields.ToDictionary(x => x.Key, x => x.Value.Editor, StringComparer.Ordinal);

    public RTDataForm()
    {
        Controls.Add(layout);
        RegisterDefaults();
        HandleCreated += OnHandleCreated;
    }

    public void RegisterEditor(Type propertyType, Func<PropertyDescriptor, Control> factory)
    {
        ArgumentNullException.ThrowIfNull(propertyType);
        ArgumentNullException.ThrowIfNull(factory);
        factories[propertyType] = factory;
    }

    public void SetModel(object value, IEnumerable<string>? propertyNames = null)
    {
        ArgumentNullException.ThrowIfNull(value);

        model = value;
        fields.Clear();

        while (layout.Controls.Count > 0)
        {
            layout.Controls[0].Dispose();
        }

        layout.RowCount = 0;
        layout.RowStyles.Clear();

        var allowed = propertyNames?.ToHashSet(StringComparer.Ordinal);

        foreach (PropertyDescriptor property in TypeDescriptor
                     .GetProperties(value)
                     .Cast<PropertyDescriptor>()
                     .Where(p => p.IsBrowsable && (allowed is null || allowed.Contains(p.Name))))
        {
            if (property.IsReadOnly && !IncludeReadOnlyProperties)
            {
                continue;
            }

            var editor = CreateEditor(property);
            editor.Enabled = !property.IsReadOnly;
            SetEditorValue(editor, property.GetValue(value), property.PropertyType);

            layout.AddField(UseDisplayName ? property.DisplayName : property.Name, editor);
            fields[property.Name] = (property, editor);
        }
    }

    public Control? GetEditor(string propertyName) =>
        fields.TryGetValue(propertyName, out var field) ? field.Editor : null;

    public void ApplyValidation(RTValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        validation.Apply(result, FieldControls);
    }

    public async Task<RTValidationResult> ValidateAsync(
        Func<object, CancellationToken, Task<RTValidationResult>> validator,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(validator);

        if (model is null)
        {
            return RTValidationResult.Success();
        }

        var result = await validator(model, cancellationToken);
        ApplyValidation(result);
        return result;
    }

    public bool TryApply(out IReadOnlyDictionary<string, string> errors)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        errors = result;

        if (model is null)
        {
            return true;
        }

        var args = new RTDataFormApplyingEventArgs(model);
        Applying?.Invoke(this, args);

        if (args.Cancel)
        {
            result["$form"] = "Apply was cancelled.";
            return false;
        }

        var values = new List<(PropertyDescriptor Property, object? Value)>();

        foreach (var field in fields.Values)
        {
            if (field.Property.IsReadOnly)
            {
                continue;
            }

            try
            {
                values.Add((field.Property, GetEditorValue(field.Editor, field.Property.PropertyType)));
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
            {
                result[field.Property.Name] = ex.Message;
            }
        }

        if (result.Count > 0)
        {
            return false;
        }

        foreach (var item in values)
        {
            try
            {
                item.Property.SetValue(model, item.Value);
            }
            catch (Exception ex)
            {
                result[item.Property.Name] = ex.InnerException?.Message ?? ex.Message;
            }
        }

        if (result.Count == 0)
        {
            Applied?.Invoke(this, EventArgs.Empty);
        }

        return result.Count == 0;
    }

    private void OnHandleCreated(object? sender, EventArgs e)
    {
        if (FindForm() is ContainerControl container)
        {
            validation.Bind(container);
        }
    }

    private Control CreateEditor(PropertyDescriptor property)
    {
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        if (factories.TryGetValue(type, out var factory))
        {
            return factory(property);
        }

        if (type.IsEnum)
        {
            var combo = new RTComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            combo.DataSource = Enum.GetValues(type);
            return combo;
        }

        return new RTRoundedTextEdit();
    }

    private void RegisterDefaults()
    {
        factories[typeof(string)] = _ => new RTRoundedTextEdit();
        factories[typeof(bool)] = p => new RTCheckBox { Text = p.DisplayName, AutoSize = true };

        foreach (var type in new[]
                 {
                     typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
                     typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal)
                 })
        {
            factories[type] = _ => new RTNumericEdit
            {
                Minimum = -1000000000000m,
                Maximum = 1000000000000m,
                DecimalPlaces = type == typeof(float) || type == typeof(double) || type == typeof(decimal) ? 4 : 0
            };
        }

        factories[typeof(DateTime)] = _ => new RTNullableDatePicker();
        factories[typeof(DateOnly)] = _ => new RTNullableDatePicker();
        factories[typeof(Color)] = _ => new RTColorEdit();
    }

    private static void SetEditorValue(Control editor, object? value, Type type)
    {
        switch (editor)
        {
            case RTRoundedTextEdit text:
                text.Text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
                break;

            case RTCheckBox check:
                check.Checked = value is bool boolean && boolean;
                break;

            case RTNumericEdit numeric:
                numeric.Value = value is null
                    ? 0
                    : Math.Clamp(
                        Convert.ToDecimal(value, CultureInfo.InvariantCulture),
                        numeric.Minimum,
                        numeric.Maximum);
                break;

            case RTComboBox combo:
                combo.SelectedItem = value;
                break;

            case RTNullableDatePicker date:
                date.Value = value switch
                {
                    DateTime dateTime => dateTime,
                    DateOnly dateOnly => dateOnly.ToDateTime(TimeOnly.MinValue),
                    _ => null
                };
                break;

            case RTColorEdit color when value is Color selectedColor:
                color.Value = selectedColor;
                break;
        }
    }

    private static object? GetEditorValue(Control editor, Type type)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        bool nullable = Nullable.GetUnderlyingType(type) is not null || !type.IsValueType;

        object? value = editor switch
        {
            RTRoundedTextEdit text => text.Text,
            RTCheckBox check => check.Checked,
            RTNumericEdit numeric => numeric.Value,
            RTComboBox combo => combo.SelectedItem,
            RTNullableDatePicker date => date.Value,
            RTColorEdit color => color.Value,
            _ => editor.Text
        };

        if (value is null)
        {
            return nullable ? null : throw new FormatException("A value is required.");
        }

        if (target == typeof(DateOnly) && value is DateTime dateTime)
        {
            return DateOnly.FromDateTime(dateTime);
        }

        if (target.IsInstanceOfType(value))
        {
            return value;
        }

        if (target.IsEnum)
        {
            return value is string text ? Enum.Parse(target, text, true) : value;
        }

        return Convert.ChangeType(value, target, CultureInfo.CurrentCulture);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            HandleCreated -= OnHandleCreated;
            validation.Dispose();
        }

        base.Dispose(disposing);
    }
}
