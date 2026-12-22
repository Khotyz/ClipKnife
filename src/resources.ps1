$props = [xml](Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'Resources.props'))
foreach ($item in $props.Project.ItemGroup.EmbeddedResource) { '/resource:' + $item.Include + ',' + $item.LogicalName }
