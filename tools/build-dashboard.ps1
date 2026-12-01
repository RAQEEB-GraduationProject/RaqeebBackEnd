# Builds the React dashboard (RaqeebFrontEnd) and copies it into the backend's wwwroot folder,
# so a normal Visual Studio "Publish" uploads the dashboard together with the API to raqeeb.tryasp.net.
#
# Run from anywhere:
#   powershell -ExecutionPolicy Bypass -File "C:\Users\moshe\source\repos\RAQEEB\tools\build-dashboard.ps1"

$ErrorActionPreference = "Stop"

$backend  = Split-Path -Parent $PSScriptRoot          # ...\RAQEEB
$frontend = Join-Path $backend "RaqeebFrontEnd"       # ...\RAQEEB\RaqeebFrontEnd
$target   = Join-Path $backend "wwwroot"              # ...\RAQEEB\wwwroot  (served by the backend)

if (-not (Test-Path (Join-Path $frontend "package.json"))) {
    throw "Frontend not found at $frontend - pull the RaqeebFrontEnd repo there first."
}

Write-Host "1/3  Building the dashboard in $frontend" -ForegroundColor Cyan
Push-Location $frontend
try {
    # The online dashboard is served by the backend itself, so the API is on the same site: "/api".
    # (A variable set here wins over .env.local, so your local .env.local is not used for this build.)
    $env:VITE_API_BASE_URL = "/api"

    npm install
    if ($LASTEXITCODE -ne 0) { throw "npm install failed" }

    npm run build
    if ($LASTEXITCODE -ne 0) { throw "npm run build failed" }
}
finally {
    Remove-Item Env:VITE_API_BASE_URL -ErrorAction SilentlyContinue
    Pop-Location
}

Write-Host "2/3  Replacing the old build in $target" -ForegroundColor Cyan
if (Test-Path $target) {
    Remove-Item (Join-Path $target "*") -Recurse -Force    # wwwroot only holds the generated dashboard build
}
else {
    New-Item -ItemType Directory -Path $target | Out-Null
}
Copy-Item (Join-Path $frontend "dist\*") $target -Recurse

Write-Host "3/3  Done. Now publish the backend (right-click RAQEEB -> Publish -> Publish)." -ForegroundColor Green
Write-Host "     Then open https://raqeeb.tryasp.net" -ForegroundColor Green
