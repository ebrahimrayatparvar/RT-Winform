# Ribbon composition and persisted customization

![Concept illustration](../images/RTRibbonLayout.svg)

`RTRibbonLayout` describes pages, groups and stable command IDs. `RTRibbonComposer` rebuilds a ribbon from an `RTCommandRegistry`, allowing command actions and enable predicates to stay outside layout data.

`RTRibbonCustomizeDialog` lets users hide/show registered commands and choose collapsed startup state. Layouts serialize to JSON.

```csharp
var layout = new RTRibbonLayout(new[] {
    new RTRibbonPageLayout("Home", new[] {
        new RTRibbonGroupLayout("Data", new[] {
            new RTRibbonCommandItem("data.refresh"),
            new RTRibbonCommandItem("data.export")
        })
    })
});

RTRibbonComposer.Apply(ribbon, commands, layout);
RTRibbonComposer.Save("ribbon.json", layout);
```
