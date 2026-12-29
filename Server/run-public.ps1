# Serverni proksi (Caddy yoki Cloudflare Tunnel) ortida ishga tushiradi.
# Oldin o'rnating: $env:GAME_DB = "..."   (parolni bu faylga yozmang)
if (-not $env:GAME_DB) { Write-Error "GAME_DB berilmagan"; exit 1 }
$env:TRUST_PROXY = "1"
$env:DOTNET_ROLL_FORWARD = "Major"
dotnet run -c Release --project $PSScriptRoot --urls http://127.0.0.1:5000
