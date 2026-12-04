param([string]$GamePath = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Cities Skylines II")
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GamePath 'Cities2_Data/Managed'
$dll = Join-Path $PSScriptRoot 'dist/DynamicProduction/DynamicProduction.dll'
foreach ($name in 'Unity.Entities','UnityEngine.CoreModule','Colossal.Core','Game') {
    $null = [Reflection.Assembly]::LoadFrom((Join-Path $managed "$name.dll"))
}
$mod = [Reflection.Assembly]::LoadFrom($dll)
$policyType = $mod.GetType('DynamicProduction.ProductionPolicy', $true)
$systemType = $mod.GetType('DynamicProduction.DynamicProductionSystem', $true)
$instanceFlags = [Reflection.BindingFlags]'Instance,NonPublic'
$staticFlags = [Reflection.BindingFlags]'Static,NonPublic'
$next = $policyType.GetMethod('NextMultiplier', $staticFlags).CreateDelegate([Func[single,long,long,single]])
foreach ($case in @(
    @(2,89,100,2.25), @(2,90,100,2), @(2,119,100,2), @(2,120,100,1.75),
    @(5,10,100,5), @(1,200,100,1), @(2,0,100,1.75), @(2,100,0,1.75)
)) {
    $actual = $next.Invoke($case[0],$case[1],$case[2])
    if ($actual -ne $case[3]) { throw "Multiplier case [$case] returned $actual." }
}

$observe = $policyType.GetMethod('Observe', $instanceFlags)
$policyField = $systemType.GetField('policy', $instanceFlags)
$multipliers = $policyType.GetField('Multipliers', $instanceFlags)
$manual = $policyType.GetField('ManualMultipliers', $instanceFlags)
$setManual = $policyType.GetMethod('SetManual', $instanceFlags)
$getTarget = $policyType.GetMethod('GetTarget', $instanceFlags)
$sampleCount = $policyType.GetField('Samples', $instanceFlags)
$extracted = $policyType.GetField('Extracted', $staticFlags).GetValue($null)
$industry = $extracted.Length
$ore = [Array]::IndexOf($extracted, [Game.Economy.Resource]::Ore)
$coal = [Array]::IndexOf($extracted, [Game.Economy.Resource]::Coal)
$lastProduction = [long[]]::new($industry + 1)
$lastConsumption = [long[]]::new($industry + 1)
$rates = [Collections.Generic.Dictionary[Game.Economy.Resource, ValueTuple[long,long]]]::new()
$original = [Activator]::CreateInstance($systemType, $true)
$policy = $policyField.GetValue($original)
function Observe-Period($target, [int]$count) {
    for ($i = 0; $i -lt $count; $i++) {
        $observe.Invoke($target, [object[]]@($rates, $lastProduction, $lastConsumption))
    }
}
function Assert-Selection($target, [int]$slot, [single]$value, [bool]$changed) {
    if ($setManual.Invoke($target, [object[]]@($slot,$value)) -ne $changed) {
        throw "Unexpected change result for slot $slot and manual selection $value."
    }
}

# Bounds, tie rounding, and invalid UI input. Repeated clicks must be a no-op.
foreach ($invalid in [single]::NaN,[single]::PositiveInfinity,[single]::NegativeInfinity) {
    Assert-Selection $policy $industry $invalid $false
}
Assert-Selection $policy -1 2 $false
Assert-Selection $policy ($industry + 1) 2 $false
foreach ($case in @(@(0.75,1), @(8,5), @(2.125,2.25))) {
    Assert-Selection $policy $industry $case[0] $true
    Assert-Selection $policy $industry $case[1] $false
    if ($getTarget.Invoke($policy,@($industry)) -ne $case[1]) { throw 'Manual target quantization failed.' }
}
$policyType.GetMethod('Reset',$instanceFlags).Invoke($policy,@())
if (($manual.GetValue($policy) -ne 0).Count -or $getTarget.Invoke($policy,@($industry)) -ne 1) {
    throw 'New-city defaults retained a manual setting.'
}

# Distinct raw-material samples also catch a swapped save slot. Only ore should increase.
for ($i = 0; $i -lt $industry; $i++) {
    $rates[$extracted[$i]] = [ValueTuple[long,long]]::new(100+$i,100+$i)
}
$rates['Ore'] = [ValueTuple[long,long]]::new(40,100)
$rates['Food'] = [ValueTuple[long,long]]::new(1,20)
$rates['Paper'] = [ValueTuple[long,long]]::new(99,80)
$rates['Plastics'] = [ValueTuple[long,long]]::new(0,2000)
$rates['Metals'] = [ValueTuple[long,long]]::new(4000,0)
Observe-Period $policy 7
if ($sampleCount.GetValue($policy) -ne 7 -or ($multipliers.GetValue($policy) -ne 1).Count -or
    $lastProduction[$industry] -ne 100 -or $lastConsumption[$industry] -ne 100) {
    throw 'The first seven observations or manufactured-sector totals changed.'
}
Observe-Period $policy 1
$values = $multipliers.GetValue($policy)
if ($sampleCount.GetValue($policy) -ne 0 -or $values[$ore] -ne 1.25 -or
    $values[$coal] -ne 1 -or $values[$industry] -ne 1) {
    throw 'The first eight-sample decision did not keep resource and sector totals independent.'
}

# Use real game serialization interfaces and the shipped system. Continue the same
# mixed window on both instances so clearing partial observations during load fails.
Observe-Period $policy 3
Assert-Selection $policy $coal 3.25 $true
$hasSample = $systemType.GetField('hasSample', $instanceFlags)
$lastFrame = $systemType.GetField('lastSampleFrame', $instanceFlags)
$hasSample.SetValue($original, $true)
$lastFrame.SetValue($original, [uint32]24592)
Add-Type @'
using System;
using System.Collections.Generic;
using System.Reflection;
public class DynamicProductionSaveProbe : DispatchProxy
{
    public readonly Queue<object> Tokens = new Queue<object>();
    protected override object Invoke(MethodInfo method, object[] args)
    {
        if (method.Name == "Write") Tokens.Enqueue(args[0]);
        else if (method.Name == "Read") args[0] = Tokens.Dequeue();
        else throw new NotSupportedException(method.Name);
        return null;
    }
}
'@
$writerType = [Colossal.Serialization.Entities.IWriter]
$readerType = [Colossal.Serialization.Entities.IReader]
$writer = [Reflection.DispatchProxy]::Create($writerType, [DynamicProductionSaveProbe])
$reader = [Reflection.DispatchProxy]::Create($readerType, [DynamicProductionSaveProbe])
$systemType.GetMethod('Serialize').MakeGenericMethod($writerType).Invoke($original, @($writer))
$legacyCount = 4 + 3 * ($industry + 1)
if ($writer.Tokens.Peek() -ne 2 -or $writer.Tokens.Count -ne ($legacyCount + $industry + 1)) {
    throw 'Unexpected v2 save header or record length.'
}
foreach ($token in $writer.Tokens) { $reader.Tokens.Enqueue($token) }
$restored = [Activator]::CreateInstance($systemType, $true)
$systemType.GetMethod('Deserialize').MakeGenericMethod($readerType).Invoke($restored, @($reader))
$loadedPolicy = $policyField.GetValue($restored)
if ($reader.Tokens.Count -ne 0 -or $sampleCount.GetValue($loadedPolicy) -ne 3 -or
    !$hasSample.GetValue($restored) -or $lastFrame.GetValue($restored) -ne 24592) {
    throw 'The in-progress observation window was not restored.'
}
foreach ($fieldName in 'Multipliers','ManualMultipliers','Production','Consumption') {
    $field = $policyType.GetField($fieldName,$instanceFlags)
    if (($field.GetValue($policy) -join ',') -ne ($field.GetValue($loadedPolicy) -join ',')) {
        throw "Save round-trip changed $fieldName."
    }
}
# Read the shipped v1 layout into a system that already has a manual selection.
$v1Reader = [Reflection.DispatchProxy]::Create($readerType, [DynamicProductionSaveProbe])
foreach ($token in @(1,$true,[uint32]24592,3)) { $v1Reader.Tokens.Enqueue($token) }
for ($slot = 0; $slot -le $industry; $slot++) {
    $v1Reader.Tokens.Enqueue([single]1.5)
    $v1Reader.Tokens.Enqueue([long](200 + $slot))
    $v1Reader.Tokens.Enqueue([long](300 + $slot))
}
$v1System = [Activator]::CreateInstance($systemType, $true)
$v1Policy = $policyField.GetValue($v1System)
Assert-Selection $v1Policy $industry 5 $true
$systemType.GetMethod('Deserialize').MakeGenericMethod($readerType).Invoke($v1System, @($v1Reader))
if ($v1Reader.Tokens.Count -ne 0 -or $sampleCount.GetValue($v1Policy) -ne 3 -or
    ($manual.GetValue($v1Policy) -ne 0).Count -or ($multipliers.GetValue($v1Policy) -ne 1.5).Count) {
    throw 'A v1 city failed to restore in automatic mode.'
}
for ($slot = 0; $slot -le $industry; $slot++) {
    if ($policyType.GetField('Production',$instanceFlags).GetValue($v1Policy)[$slot] -ne (200 + $slot) -or
        $policyType.GetField('Consumption',$instanceFlags).GetValue($v1Policy)[$slot] -ne (300 + $slot)) {
        throw 'A v1 observation slot was not preserved.'
    }
}
$rates['Ore'] = [ValueTuple[long,long]]::new(145,100)
$rates['Coal'] = [ValueTuple[long,long]]::new(20,100)
$rates['Paper'] = [ValueTuple[long,long]]::new(45,80)
foreach ($target in $policy,$loadedPolicy) {
    Observe-Period $target 5
    $values = $multipliers.GetValue($target)
    if ($sampleCount.GetValue($target) -ne 0 -or $values[$ore] -ne 1.25 -or
        $values[$coal] -ne 1 -or $getTarget.Invoke($target,@($coal)) -ne 3.25 -or $values[$industry] -ne 1.25) {
        throw 'The second decision did not use all eight observations.'
    }
    # Release coal one sample before the shared boundary. Industry stays independently fixed.
    Assert-Selection $target $industry 2 $true
    Observe-Period $target 7
    Assert-Selection $target $coal 0 $true
    Assert-Selection $target $coal 0 $false
    if ($getTarget.Invoke($target,@($coal)) -ne 3.25) { throw 'Releasing manual control changed the target immediately.' }
    Observe-Period $target 1
    if ($getTarget.Invoke($target,@($coal)) -ne 3.5 -or $getTarget.Invoke($target,@($industry)) -ne 2 -or
        $values[$industry] -ne 1.25) { throw 'Automatic resumption or independent manual control failed.' }
}
Write-Output 'Passed automatic thresholds, manual selection and resumption, sector aggregation, v1 migration, and v2 save/load continuation.'
