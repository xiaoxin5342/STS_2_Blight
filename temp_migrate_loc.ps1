$ErrorActionPreference='Stop'
$root='D:\laji\godot\blight'
$file=Join-Path $root 'Scripts\Localization\BlightLocalization.cs'
$content=Get-Content -Raw -Path $file

function Get-DictBody([string]$name){
  $pattern = "private static readonly Dictionary<string, string> $name = new Dictionary<string, string>\s*\{(?<body>[\s\S]*?)\n\s*\};"
  $m=[regex]::Match($content,$pattern)
  if(-not $m.Success){ throw "Dictionary $name not found" }
  return $m.Groups['body'].Value
}

function Parse-Entries([string]$body){
  $entries=[ordered]@{}
  $rx='\["(?<k>(?:\\.|[^"])*)"\]\s*=\s*"(?<v>(?:\\.|[^"])*)"\s*,'
  foreach($m in [regex]::Matches($body,$rx)){
    $k=$m.Groups['k'].Value
    $v=$m.Groups['v'].Value
    $v=$v -replace '\\"','"' -replace '\\\\','\'
    $entries[$k]=$v
  }
  return $entries
}

function Get-TableName([string]$key){
  if($key -like '*_RELIC.*'){ return 'relics' }
  if($key -like '*_ENCHANTMENT.*'){ return 'enchantments' }
  if($key -like '*_POWER.*'){ return 'powers' }
  if($key -like 'BLIGHT_SAND_SPEAR.*'){ return 'cards' }
  if($key -like 'BLIGHT_RUN_TAG.*' -or $key -like 'BLIGHT_A3_*' -or $key -like 'BLIGHT_A4_*'){ return 'modifiers' }
  return 'ui'
}

$dictNames=@('English','Chinese','Russian')
$langMap=@{ English='eng'; Chinese='zhs'; Russian='rus' }
$tables=@('ui','relics','enchantments','modifiers','powers','cards')

foreach($dn in $dictNames){
  $body=Get-DictBody $dn
  $entries=Parse-Entries $body
  $lang=$langMap[$dn]
  $groups=@{}
  foreach($t in $tables){ $groups[$t]=[ordered]@{} }

  foreach($k in $entries.Keys){
    $t=Get-TableName $k
    $groups[$t][$k]=$entries[$k]
  }

  foreach($t in $tables){
    $dir=Join-Path $root ("localization\\$lang")
    if(-not (Test-Path $dir)){ New-Item -ItemType Directory -Path $dir | Out-Null }
    $path=Join-Path $dir ("$t.json")
    $json = ($groups[$t] | ConvertTo-Json -Depth 8)
    Set-Content -Path $path -Value $json -Encoding UTF8
  }
}

Write-Output 'OK'
