# 从 0.7.0 升级演练 / Rehearse the 0.7.0 upgrade

从仓库根目录在 PowerShell 7.4+ 中运行。需要仓库 `global.json` 指定的 .NET SDK、本地 Git 提交 `a4ffd0c`，以及可用于还原依赖的 NuGet 源。两个阶段分别从本地构建 `Bzs.Blazor` 0.7.0 和 0.10.0-preview.1，并在临时目录中使用包引用编译消费应用。

Run from the repository root in PowerShell 7.4 or later. Use the .NET SDK selected by `global.json`, a local copy of commit `a4ffd0c`, and a NuGet source for dependencies. The two stages build `Bzs.Blazor` 0.7.0 and 0.10.0-preview.1 locally and compile package-only consumers in a temporary directory.

参见[升级指南](../../docs/migration/upgrade.md)和[外观字段映射](../../docs/migration/appearance.md)。See the [upgrade guide](../../docs/migration/upgrade.md) and [appearance mappings](../../docs/migration/appearance.md).

## 构建与还原 / Build and restore

以下命令把旧提交解包到临时目录，从当前源码构建预览包，并为每个包版本分别使用空的包缓存。精确的 NuGet 源映射保证 `Bzs.Blazor` 来自本次构建的本地包目录。依赖项使用 `nuget.org`，也可以把配置中的该源换成公司的依赖镜像。

The commands extract the old commit into a temporary directory, build the preview from the current source, and use a fresh package cache for each version. Exact NuGet source mapping resolves `Bzs.Blazor` from the packages built in this run. Dependencies use `nuget.org`. You can substitute your organization's dependency mirror in the temporary config.

```powershell
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = (Get-Location).Path
$run = Join-Path ([IO.Path]::GetTempPath()) "bzs-upgrade-$([guid]::NewGuid().ToString('N'))"
$legacy = Join-Path $run 'legacy'
$preview = Join-Path $run 'preview'
$feed = Join-Path $run 'feed'
New-Item -ItemType Directory -Path $legacy, $preview, $feed | Out-Null

$archive = Join-Path $run 'legacy.zip'
git archive --format=zip --output=$archive a4ffd0c
Expand-Archive -LiteralPath $archive -DestinationPath $legacy
dotnet pack "$legacy/src/Bzs.Blazor/Bzs.Blazor.csproj" -c Release -o $feed
dotnet pack 'src/Bzs.Blazor/Bzs.Blazor.csproj' -c Release -o $feed

$config = Join-Path $run 'NuGet.Config'
@'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="upgrade-local" value="feed" />
    <add key="dependencies" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="upgrade-local"><package pattern="Bzs.Blazor" /></packageSource>
    <packageSource key="dependencies"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
'@ | Set-Content -LiteralPath $config -Encoding utf8

$template = Join-Path $repo 'scripts/package-consumer'
Get-ChildItem -LiteralPath $template -File -Recurse | ForEach-Object {
    $relative = [IO.Path]::GetRelativePath($template, $_.FullName)
    if ($relative -notmatch '(^|[\\/])(bin|obj)([\\/]|$)') {
        $target = Join-Path $preview $relative
        New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $target
    }
}

# Both the package template and release verification use these shared Razor sources.
$opticalSource = Join-Path $repo 'samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Components/OpticalEdit'
$opticalTarget = Join-Path $preview 'Bzs.Blazor.Consumer/Components/OpticalEdit'
New-Item -ItemType Directory -Path $opticalTarget | Out-Null
Get-ChildItem -LiteralPath $opticalSource -File | Copy-Item -Destination $opticalTarget

$legacyConsumer = Join-Path $legacy 'scripts/package-consumer'
Copy-Item -LiteralPath 'scripts/upgrade-consumer/LegacyWorkbench.razor.txt' `
    -Destination "$legacyConsumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeWorkbench.razor"

function Build-UpgradeConsumer($consumer, $version) {
    foreach ($name in 'Bzs.Blazor.Consumer', 'Bzs.Blazor.Consumer.Client') {
        $project = Join-Path $consumer "$name/$name.csproj"
        [xml]$definition = Get-Content -LiteralPath $project -Raw
        $reference = $definition.SelectSingleNode('/Project/ItemGroup/PackageReference[@Include="Bzs.Blazor"]')
        if ($null -eq $reference) { throw "Missing Bzs.Blazor PackageReference in $project" }
        $reference.SetAttribute('Version', "[$version]")
        $definition.Save($project)
    }

    $hostProject = Join-Path $consumer 'Bzs.Blazor.Consumer/Bzs.Blazor.Consumer.csproj'
    dotnet restore $hostProject --configfile $config --packages "$run/packages-$version"
    foreach ($name in 'Bzs.Blazor.Consumer', 'Bzs.Blazor.Consumer.Client') {
        $assets = Get-Content -LiteralPath "$consumer/$name/obj/project.assets.json" -Raw | ConvertFrom-Json -AsHashtable
        if ($assets.libraries["Bzs.Blazor/$version"].type -ne 'package') {
            throw "$name did not resolve the expected Bzs.Blazor/$version package."
        }
    }
    dotnet build $hostProject -c Release --no-restore -warnaserror:RZ10012
}

Build-UpgradeConsumer $legacyConsumer '0.7.0'
Build-UpgradeConsumer $preview '0.10.0-preview.1'
```

旧提交使用当时的依赖版本，还原时可能报告 NuGet 审核警告。解包后的源码没有 Git 元数据，可能出现 Source Link 警告。这些包用于本地演练。

The archived dependency versions can produce NuGet audit warnings. Extracted source can also produce Source Link warnings because it has no Git metadata. These packages are for the local rehearsal.

## 启动与操作 / Run and exercise

在刚才的终端中先运行旧应用。操作完成后按 Ctrl+C，再运行预览应用。两个地址只监听本机。如端口被占用，请同时替换启动命令、访问地址和测试配置中的端口。

Run the legacy app first in the same terminal. Press Ctrl+C when done, then run the preview app. Both addresses listen on loopback. If a port is occupied, change it in the launch command, browser address, and test configuration together.

```powershell
dotnet run --project "$legacyConsumer/Bzs.Blazor.Consumer/Bzs.Blazor.Consumer.csproj" `
    -c Release --no-build --no-launch-profile -- --urls http://127.0.0.1:5271 --environment Development
```

访问 `http://127.0.0.1:5271/upgrade`。应看到 `Owner` 列，且 `Legacy code` 已隐藏。聚焦 `Archive draft` 后按 Enter，看到 `Draft archived`。选中首行并转到下一页，应显示 `Page 2 · Selected 1`。

Open `http://127.0.0.1:5271/upgrade`. Confirm that `Owner` is visible and `Legacy code` is hidden. Focus `Archive draft` and press Enter to see `Draft archived`. Select the first row and advance to the next page. The output should read `Page 2 · Selected 1`.

```powershell
dotnet run --project "$preview/Bzs.Blazor.Consumer/Bzs.Blazor.Consumer.csproj" `
    -c Release --no-build --no-launch-profile -- --urls http://127.0.0.1:5272 --environment Development
```

访问 `http://127.0.0.1:5272/upgrade`。Open `http://127.0.0.1:5272/upgrade`.

| 操作 | 验收结果 | Action | Expected result |
| --- | --- | --- | --- |
| 查看归档操作、头像和表格。按 Tab 聚焦归档按钮，再按 Enter。 | 错误色描边、小按钮、大头像、紧凑表格。按钮保留键盘焦点环并显示成功通知 `Draft archived`。 | Inspect the action, avatar and grid. Tab to Archive draft, then press Enter. | Error-coloured outline, small button, large avatar and compact grid. The action keeps its keyboard focus ring and shows the success toast `Draft archived`. |
| 核对迁移后的列。 | `Lead` 排在 `Report` 前，应用保存的宽度分别为 160 和 210 CSS px。`Region` 在末尾并沿用列声明默认值。 | Check the migrated columns. | `Lead` precedes `Report`, with saved widths of 160 and 210 CSS px. `Region` follows with its declaration defaults. |
| 取消 `Accept changes`，依次选中首行、转到下一页、在 `列` 菜单中隐藏 `Lead`。 | 分别显示 `Declined selection`、`Declined query` 和 `Declined layout`，页码、选中项和 `Lead` 可见性保留。 | Clear `Accept changes`. Select the first row, advance a page, then hide `Lead` from the `列` chooser. | Each proposal is declined independently. Page, selection, and Lead visibility retain their accepted values. |
| 重新选中 `Accept changes` 并重复三次操作。 | 显示 `Page 2 · Selected 1`，`Lead` 隐藏，第二页显示 `Channel`。 | Turn on `Accept changes` and repeat the three actions. | The output reads `Page 2 · Selected 1`, Lead is hidden, and page two shows Channel. |
| 点击 `Restore migrated columns`，再点击 `Read unknown version`。 | `Lead` 恢复。未知版本显示 `Previous view kept`，保留列布局、页码和选中项。 | Click `Restore migrated columns`, then `Read unknown version`. | Lead returns. The unsupported version reports `Previous view kept` and retains the layout, page, and selection. |

## 自动验证 / Automated check

应用运行期间在另一终端从仓库根目录执行。以下先给出旧应用参数。测试预览应用时，将 URL 端口改为 `5272`，将 `BZS_UPGRADE_STAGE` 改为 `preview`。每个阶段应有一个通过的测试。

While the app is running, run this from the repository root in another terminal. The commands show the legacy parameters. For the preview app, use port `5272` and set `BZS_UPGRADE_STAGE` to `preview`. Expect one passing test per stage.

```powershell
$test = 'tests/Bzs.Blazor.BrowserTests/Bzs.Blazor.BrowserTests.csproj'
dotnet build $test -c Release
pwsh -NoProfile -File 'tests/Bzs.Blazor.BrowserTests/bin/Release/net10.0/playwright.ps1' install chromium
$env:BZS_EFFECTS_PACKAGE_COMBINATION = 'core'
$env:BZS_UPGRADE_STAGE = 'legacy'
$env:BZS_PACKAGE_CONSUMER_BASE_URL = 'http://127.0.0.1:5271/'
dotnet test $test -c Release --no-build --no-restore --filter 'FullyQualifiedName~UpgradePackageTests'
```

参见 [0.7.0 页面](LegacyWorkbench.razor.txt)、[迁移后的页面](../package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeWorkbench.razor)、[配置转换](../package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeView.cs)和[浏览器测试](../../tests/Bzs.Blazor.BrowserTests/UpgradePackageTests.cs)。

See the [0.7.0 page](LegacyWorkbench.razor.txt), [migrated page](../package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeWorkbench.razor), [settings converter](../package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeView.cs), and [browser test](../../tests/Bzs.Blazor.BrowserTests/UpgradePackageTests.cs).

## 验证记录 / Rehearsal result

2026-12-27 使用 .NET SDK 10.0.302 编译了从 `a4ffd0c` 打包的 0.7.0 消费应用和本地 0.10.0-preview.1 消费应用，两个阶段各通过一次 Chromium 测试。预览应用验证了 30 CSS px 的小按钮、42 CSS px 的大头像、键盘焦点与成功通知，以及三组表格提议分别接受或拒绝。恢复 `Lead` 时保留第二页及已选记录，读取未知版本后同一布局仍可用。

On 2026-12-27, both Release consumers built with .NET SDK 10.0.302 using the 0.7.0 package from `a4ffd0c` and the local 0.10.0-preview.1 package. One Chromium test passed for each stage. The preview verified a 30 CSS px small button, a 42 CSS px large avatar, keyboard focus, a success toast, and independent acceptance and rejection of the grid's three state groups. Restoring Lead retained page two and the selected record, and reading an unknown version preserved that layout.
