# RTRoundedTextEdit

![Concept preview](../images/RTRoundedTextEdit.svg)

Custom rounded editor chrome around a native TextBox, preserving IME, clipboard and text selection. Supports focus/error borders, PlaceholderText, ReadOnly, password masking, MaxLength, CharacterCasing, prefix/suffix text or images and clickable adornments through `PrefixClick` / `SuffixClick`. RTL swaps adornment placement automatically.

```csharp
var edit = new RTRoundedTextEdit { PlaceholderText = "Search", PrefixText = "⌕", SuffixText = "×" };
edit.SuffixClick += (_,_) => edit.Clear();
```
