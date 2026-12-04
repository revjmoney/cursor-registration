$exe = Join-Path $env:TEMP "cursorreg_tests_$PID.exe"
& "$PSScriptRoot\Build.ps1" -Test -OutExe $exe
& $exe $PSScriptRoot
$code = $LASTEXITCODE
Remove-Item $exe
exit $code
