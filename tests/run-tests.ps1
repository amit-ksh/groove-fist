$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    dotnet 'test' 'RoninRumble.sln' '--logger' 'console;verbosity=minimal' `
        '--logger' 'trx;LogFileName=tests.trx' '--results-directory' '.godot\test-results' `
        '--blame-hang-timeout' '15s' '--' 'RunConfiguration.MaxCpuCount=0' 'xUnit.ParallelizeTestCollections=true'
    exit $LASTEXITCODE
} finally {
    Pop-Location
}