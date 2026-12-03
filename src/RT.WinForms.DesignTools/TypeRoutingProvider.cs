using Microsoft.DotNet.DesignTools.TypeRouting;

namespace RT.WinForms.DesignTools;

[ExportTypeRoutingDefinitionProvider]
internal sealed class RTTypeRoutingProvider:TypeRoutingDefinitionProvider
{
    public override IEnumerable<TypeRoutingDefinition> GetDefinitions()=>new[]
    {
        new TypeRoutingDefinition(TypeRoutingKinds.Designer,"RTControlDesigner",typeof(RTControlDesigner))
    };
}