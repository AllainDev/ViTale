$ErrorActionPreference = 'Stop'

$grok = [bool]$env:GROQ_API_KEY
$grokList = [bool]$env:GROQ_API_KEYS
$dbcs = [bool]$env:DB_CONNECTION_STRING

Write-Host "GROQ_API_KEY set: $grok (length $(if ($grok) { $env:GROQ_API_KEY.Length } else { 0 }))"
Write-Host "GROQ_API_KEYS set: $grokList (length $(if ($grokList) { $env:GROQ_API_KEYS.Length } else { 0 }))"
Write-Host "DB_CONNECTION_STRING set: $dbcs (length $(if ($dbcs) { $env:DB_CONNECTION_STRING.Length } else { 0 }))"
