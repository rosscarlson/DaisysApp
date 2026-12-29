<#
  Builds a release: the two downloads and the modules the wrapper downloads, all from the same source.
    - Daisy's App: self-contained (the .NET runtime inside, nothing else to install), with every module that
      src\Modules\modules.json puts in it, in modules\<name>\ beside it. -> DaisysApp-Setup-<version>.exe
    - The wrapper ($WrapperName): the same program with no modules, framework-dependent (its installer gets
      Microsoft's .NET 8 Desktop Runtime if it isn't there), so it's small; it downloads the modules you pick.
      -> <WrapperName>-Setup-<version>.exe
    - Each module modules.json offers the wrapper, zipped: Module-<name>-<version>.zip, and the list of them with
      what each is, its size and SHA-256: Modules-<version>.json (written by the app itself, from the modules' DLLs).
    - A product (its own repository's folder, e.g. SimEffects Analysis; products\README.md): the same program as an
      app of its own, with only its modules, its own name, title, icon, layout and version (its product.json), self-contained.
      -> <Name>-Setup-<its version>.exe (only that: -Product builds nothing else)
  By default only Daisy's App is built (the user's wish, 2026-10-29: releases carry only its installer); -Full
  builds the wrapper and the module zips too.
  Usage:  .\build.ps1                 # version from src\Directory.Build.props
          .\build.ps1 -Version 0.2.0  # override (the release workflow passes the tag)
          .\build.ps1 -Full           # the wrapper, Module-*.zip and Modules-*.json as well
          .\build.ps1 -Lan            # no installer: a LAN build on the share (\\PLEX\Array\Temp\build) that the
                                      # update check offers beside GitHub's (LanUpdates.cs); -Share another folder.
                                      # Its version is the next letter after the number (4.23.1a, 4.23.1b…: the
                                      # share's last of that number + 1); -Version 4.23.1c sets it. Only LAN builds
                                      # have letters; GitHub's releases are numbers only
          .\build.ps1 -Product SimEffectsAnalysis   # a product (version from its product.json)
          .\build.ps1 -Product 'D:\...\SimEffects Analysis'   # a product kept in its own repository (its folder)
#>
param([string]$Version, [switch]$Full, [string]$Product, [switch]$Lan, [string]$Share = '\\PLEX\Array\Temp\build', [switch]$Force)
$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot

# The wrapper: its program's name (and its installer's, settings folder's and update tasks'), its name in Windows, and
# its installer's AppId (never change the Guid once released; renaming the wrapper later keeps it).
$WrapperName = 'Wrapper'
$WrapperTitle = 'Wrapper'
$WrapperGuid = '00491034-12CC-4C0A-9521-36F4FFE15972'

$proj = Join-Path $root 'src\DaisysApp\DaisysApp.csproj'
# a product: its name, title, version, icon, installer AppId, modules and layout (its folder's product.json)
$prod = $null
if ($Product) {
    if ($Full -or $Lan) { throw '-Full or -Lan, or -Product: one or the other' }
    # (since SimEffects Analysis 0.2.2 a product can live in its own repository: its folder's path)
    $prodDir = if (Test-Path (Join-Path $Product 'product.json')) { (Resolve-Path $Product).Path } else { Join-Path $root "products\$Product" }
    $prod = Get-Content (Join-Path $prodDir 'product.json') -Raw | ConvertFrom-Json
    $prodIcon = Join-Path $prodDir 'icon.ico'
    if (-not $Version) { $Version = $prod.Version }
}
if (-not $Version) {
    $Version = [regex]::Match((Get-Content (Join-Path $root 'src\Directory.Build.props') -Raw), '<Version>(.+?)</Version>').Groups[1].Value
}

# a LAN build's letter (since 4.23.1a): the program says 4.23.1a, every assembly 4.23.1
$letter = ''
if ($Version -match '^(\d+\.\d+\.\d+)([a-z]|z[a-z])$') { $Version = $Matches[1]; $letter = $Matches[2] }
if ($letter -and -not $Lan) { throw "A version with a letter ($Version$letter) is a LAN build's only: -Lan" }
if ($Lan -and -not $letter) {
    # the next after the share's builds of this number (the newest three are kept, so the last is there)
    # (a..z, then za..zz since 4.34.0za: each a number, 1-52)
    function Rank([string]$s) { if ($s.Length -eq 1) { [int][char]$s - 96 } else { 26 + [int][char]$s[1] - 96 } }
    function Letters([int]$r) { if ($r -le 26) { [string][char](96 + $r) } else { 'z' + [string][char](96 + $r - 26) } }
    $next = 1
    foreach ($m in Get-ChildItem $Share -Filter manifest.json -Recurse -Depth 1 -ErrorAction SilentlyContinue) {
        $b = Get-Content $m.FullName -Raw | ConvertFrom-Json
        $v = if ($b.FullLabel) { $b.FullLabel } elseif ($b.Label) { $b.Label } else { $b.Version }
        if ($v -match "^$([regex]::Escape($Version))([a-z]|z[a-z])$" -and (Rank $Matches[1]) -ge $next) { $next = (Rank $Matches[1]) + 1 }
    }
    if ($next -gt 52) { throw "$Version has had 52 LAN builds: bump the version" }
    $letter = Letters $next
}
$label = "$Version$letter"
# (the program's informational version carries the letter: UpdateService.CurrentLabel)
$labelled = @(if ($letter) { "-p:InformationalVersion=$label" })

$artifacts = Join-Path $root 'artifacts'
$publish = Join-Path $artifacts $(if ($prod) { "publish-$($prod.Name)" } else { 'publish' })
$built = Join-Path $artifacts 'modules'
$wrapperDir = Join-Path $artifacts "publish-$WrapperName"
foreach ($d in @($publish, $built, $wrapperDir)) { if (Test-Path $d) { Remove-Item $d -Recurse -Force } }
New-Item -ItemType Directory -Force $artifacts | Out-Null
Get-ChildItem $artifacts -File | Where-Object { $_.Name -like 'Module-*.zip' -or $_.Name -like 'Modules-*.json' -or $_.Name -like '*-Setup-*.exe' } | Remove-Item -Force

# which module goes where (a folder that isn't listed goes in both)
$list = (Get-Content (Join-Path $root 'src\Modules\modules.json') -Raw | ConvertFrom-Json).Modules
function Listed([string]$name, [string]$what) {
    $m = $list | Where-Object { $_.Name -eq $name }
    if (-not $m) { return $true }
    return [bool]$m.$what
}

# ---- Daisy's App (or a product): self-contained
# (a product's icon and name in the program's file details, which Task Manager shows)
$named = if ($prod) { @("-p:ApplicationIcon=$prodIcon", "-p:Product=$($prod.Title)", "-p:AssemblyTitle=$($prod.Title)") } else { @() }
# (ContinuousIntegrationBuild: the same code builds the same bytes wherever it's built, for LAN builds)
dotnet publish $proj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none -p:ContinuousIntegrationBuild=true -p:Version=$Version @named @labelled -o $publish
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
if ($prod) {
    # the program under the product's name (AppPaths takes its name from it), its title and tag prefix (app.json:
    # AppPaths.Product) and its tray icon (app.ico)
    Move-Item (Join-Path $publish 'DaisysApp.exe') (Join-Path $publish "$($prod.Name).exe")
    # (since 0.2.1: its tabs, the sub-tabs made only for them, and its one game)
    $app = [ordered]@{ Title = $prod.Title; TagPrefix = $prod.TagPrefix }
    foreach ($k in 'Tabs', 'Hidden', 'Game', 'Hide', 'Repo', 'Settings', 'Ask') { if ($prod.$k) { $app[$k] = $prod.$k } }
    [IO.File]::WriteAllText((Join-Path $publish 'app.json'), ($app | ConvertTo-Json -Depth 5))
    Copy-Item $prodIcon (Join-Path $publish 'app.ico')
}

# ---- the wrapper: the same program, framework-dependent
if ($Full) {
    dotnet publish $proj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true `
        -p:DebugType=none -p:Version=$Version -o $wrapperDir
    if ($LASTEXITCODE) { throw 'dotnet publish of the wrapper failed' }
    Move-Item (Join-Path $wrapperDir 'DaisysApp.exe') (Join-Path $wrapperDir "$WrapperName.exe")
}

# ---- the modules: every one built once, into artifacts\modules\<name>
# What the app already carries (DaisysApp.Core and its packages): a module's copies of these are left out.
dotnet build $proj -c Release -p:ContinuousIntegrationBuild=true -p:Version=$Version | Out-Null
if ($LASTEXITCODE) { throw 'dotnet build of the app failed' }
$appHas = Get-ChildItem (Join-Path $root 'src\DaisysApp\bin\Release\net8.0-windows') -Filter *.dll | ForEach-Object Name

$names = @()
# (since 4.23.0) the modules carry the minor version only (4.23.0 for every 4.23.x), so a module that hasn't changed
# is the same file in a patch and a LAN build copies only what has; the program carries the whole version
$moduleVersion = ([version]$Version).ToString(2) + '.0'
foreach ($module in Get-ChildItem (Join-Path $root 'src\Modules') -Filter *.csproj -Recurse) {
    $name = $module.Directory.Name
    if ($prod -and $prod.Modules -notcontains $name) { continue }
    if (-not ($list | Where-Object { $_.Name -eq $name })) { Write-Warning "$name isn't in src\Modules\modules.json: it goes in both" }
    dotnet build $module.FullName -c Release -p:Version=$moduleVersion -p:DebugType=none -p:ContinuousIntegrationBuild=true "-p:ModulesOut=$built"
    if ($LASTEXITCODE) { throw "dotnet build of $name failed" }
    $dir = Join-Path $built $name
    Get-ChildItem $dir -File | Where-Object { $appHas -contains $_.Name -or $_.Name -like '*.runtimeconfig.json' -or $_.Extension -eq '.pdb' } |
        Remove-Item -Force
    # (debug files a package carries in its subfolders, e.g. a native DLL's)
    Get-ChildItem $dir -Recurse -Filter *.pdb | Remove-Item -Force
    # a package's WebAssembly build (System.Text.Encodings.Web brings one) has no use on Windows
    $browser = Join-Path $dir 'runtimes\browser'
    if (Test-Path $browser) { Remove-Item $browser -Recurse -Force }
    $runtimes = Join-Path $dir 'runtimes'
    if ((Test-Path $runtimes) -and -not (Get-ChildItem $runtimes -Recurse -File)) { Remove-Item $runtimes -Recurse -Force }
    $names += $name
}

# Daisy's App's modules (a product's: its own)
New-Item -ItemType Directory -Force (Join-Path $publish 'modules') | Out-Null
foreach ($name in $names | Where-Object { $prod -or (Listed $_ 'DaisysApp') }) { Copy-Item (Join-Path $built $name) (Join-Path $publish 'modules') -Recurse }
# (a product leaves out Video's virtual webcam: Windows knows it as Daisy's App's, by one name and class id)
if ($prod) { $camera = Join-Path $publish 'modules\Video\camera'; if (Test-Path $camera) { Remove-Item $camera -Recurse -Force } }

# the wrapper's: a zip each, and the list
if ($Full) {
Add-Type -AssemblyName System.IO.Compression.FileSystem
$offered = @($names | Where-Object { Listed $_ 'Wrapper' })
foreach ($name in $offered) {
    [IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $built $name), (Join-Path $artifacts "Module-$name-$Version.zip"), 'Optimal', $false)
}
$catalog = Join-Path $artifacts "Modules-$Version.json"
$p = Start-Process (Join-Path $publish 'DaisysApp.exe') -Wait -PassThru -ArgumentList (@('--write-catalog', "`"$built`"", "`"$artifacts`"", $Version, "`"$catalog`"") + $offered)
if ($p.ExitCode -or -not (Test-Path $catalog)) {
    $why = if (Test-Path "$catalog.error.txt") { Get-Content "$catalog.error.txt" -Raw } else { "exit code $($p.ExitCode)" }
    throw "Writing the list of modules failed: $why"
}
Get-Item $catalog
}

# ---- a LAN build: the files on the share, signed (the key: %APPDATA%\DaisysApp-Build\lan-update-key.pem), no installer
if ($Lan) {
    $key = Join-Path $env:APPDATA 'DaisysApp-Build\lan-update-key.pem'
    if (-not (Test-Path $key)) { throw "No LAN build key at $key (it's on PLEX: copy it from there)" }
    $commit = (git -C $root rev-parse --short=10 HEAD).Trim()
    if (git -C $root status --porcelain --untracked-files=no) { $commit += '-dirty' }
    # (two sessions at once: a build made without the last one's commit would take its fixes off every PC)
    $current = Join-Path $Share 'current.json'
    if (-not $Force -and (Test-Path $current)) {
        $last = Get-Content (Join-Path $Share "$((Get-Content $current -Raw | ConvertFrom-Json).Id)\manifest.json") -Raw | ConvertFrom-Json
        $lastCommit = ($last.Commit -replace '-dirty$', '')
        git -C $root merge-base --is-ancestor $lastCommit HEAD 2>$null
        if ($LASTEXITCODE) { throw "The share's build $($last.Id) has commit $lastCommit, which this one hasn't: merge it first (or -Force)" }
    }
    $tag = (git -C $root describe --tags --abbrev=0 --match 'v*' HEAD).Trim()
    $commits = Join-Path $artifacts 'lan-commits.txt'
    Set-Content $commits -Encoding utf8 -Value @(git -C $root log --format='%h %s' "$tag..HEAD")
    $done = Join-Path $artifacts 'lan-build.txt'
    $failed = Join-Path $artifacts 'lan-build.error.txt'
    foreach ($f in $done, $failed) { if (Test-Path $f) { Remove-Item $f } }
    $p = Start-Process (Join-Path $publish 'DaisysApp.exe') -Wait -PassThru -ArgumentList @('--lan-pack', "`"$publish`"", "`"$Share`"", $label, $commit, "`"$commits`"", "`"$key`"")
    if ($p.ExitCode -or -not (Test-Path $done)) {
        throw "The LAN build failed: $(if (Test-Path $failed) { Get-Content $failed -Raw } else { "exit code $($p.ExitCode)" })"
    }
    "LAN build $(Get-Content $done) is on $Share"
    return
}

# ---- the installers
$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found (winget install JRSoftware.InnoSetup)' }

if ($prod) {
    & $iscc /Q "/DAppVersion=$Version" "/DPublishDir=$publish" "/O$artifacts" "/DAppName=$($prod.Title)" "/DAppShortName=$($prod.Name)" `
        "/DAppGuid=$($prod.Guid)" "/DAppDir=$($prod.Title)" "/DSetupIcon=$prodIcon" "/DNoLinks=1" (Join-Path $root 'installer\DaisysApp.iss')
    if ($LASTEXITCODE) { throw "Inno Setup compile of $($prod.Title) failed" }
    Get-Item (Join-Path $artifacts "$($prod.Name)-Setup-$Version.exe")
    return
}
& $iscc /Q "/DAppVersion=$Version" "/DPublishDir=$publish" "/O$artifacts" (Join-Path $root 'installer\DaisysApp.iss')
if ($LASTEXITCODE) { throw 'Inno Setup compile failed' }
Get-Item (Join-Path $artifacts "DaisysApp-Setup-$Version.exe")

if (-not $Full) { return }
& $iscc /Q "/DAppVersion=$Version" "/DPublishDir=$wrapperDir" "/O$artifacts" "/DAppName=$WrapperTitle" "/DAppShortName=$WrapperName" `
    "/DAppGuid=$WrapperGuid" "/DAppDir=$WrapperTitle" "/DNeedsDotNet=1" (Join-Path $root 'installer\DaisysApp.iss')
if ($LASTEXITCODE) { throw 'Inno Setup compile of the wrapper failed' }
Get-Item (Join-Path $artifacts "$WrapperName-Setup-$Version.exe")
