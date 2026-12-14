# Local integration check for FullInspector's startup assembly scan.
param([string]$ProfileFolder, [string]$Plugin)
$ErrorActionPreference = 'Stop'
$bep = $ProfileFolder
if ((Split-Path $bep -Leaf) -ine 'BepInEx') { $bep = Join-Path $bep 'BepInEx' }
[void][Reflection.Assembly]::LoadFrom((Join-Path $bep 'core\Mono.Cecil.dll'))
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($Plugin)
try {
    foreach ($type in $module.GetTypes()) {
        foreach ($field in $type.Fields) {
            if ($field.FieldType.Scope.Name -in 'Gunfig','ModTheGungeonAPI') {
                throw "Optional plugin required at type load by $($field.FullName)"
            }
        }
    }
} finally {
    $module.Dispose()
}
