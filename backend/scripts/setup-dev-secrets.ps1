# Sets the local development secrets of the API (stored outside Git with dotnet user-secrets).
# Usage, from the backend folder:
#   powershell -ExecutionPolicy Bypass -File scripts/setup-dev-secrets.ps1 -DbPassword <postgres password>
param(
    [Parameter(Mandatory = $true)][string] $DbPassword,
    [string] $DbUser = 'postgres',
    [string] $Database = 'flowlens'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\FlowLens.Api'

$connection = "Host=localhost;Port=5432;Database=$Database;Username=$DbUser;Password=$DbPassword"
dotnet user-secrets --project $project set 'ConnectionStrings:Default' $connection | Out-Null

$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$signingKey = -join ($bytes | ForEach-Object { $_.ToString('x2') })
dotnet user-secrets --project $project set 'Jwt:SigningKey' $signingKey | Out-Null

Write-Host 'Secrets set:'
dotnet user-secrets --project $project list | ForEach-Object { ($_ -split ' = ')[0] }
