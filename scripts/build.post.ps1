param([string]$Root, [string]$Out, [string]$GameDir)
# Safety net for the reference-only RagePluginHook stub: every RAGE member a pack calls must be in ref\rage_catalog.txt.
# Needs Node.js; without it the check is skipped with a message (the compiler still only accepts the stub's members).
if (!(Get-Command node -ErrorAction SilentlyContinue)) { 'RAGE_REFS_SKIPPED node not found: install Node.js to run tools\check_refs.js'; $global:LASTEXITCODE = 0; return }
$dlls = @('LSInterceptor', 'LSMajorIncident', 'BlaineCountyOps') | ForEach-Object { Join-Path $Out ($_ + '.dll') }
$res = & node (Join-Path $Root 'tools\check_refs.js') (Join-Path $Root 'ref\rage_catalog.txt') @dlls 2>&1
$code = $LASTEXITCODE
$res | ForEach-Object { [string]$_ }
if ($code -ne 0) { throw 'RAGE calls not verified (see NOT_IN_CATALOG / WRONG_KIND)' }
