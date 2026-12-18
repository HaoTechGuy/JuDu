param([switch]$TestHost,[switch]$NativeOnly)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
Set-Location -LiteralPath $PSScriptRoot
New-Item -ItemType Directory -Force -Path 'obj','bin' | Out-Null
$env:TEMP=(Resolve-Path .\obj).Path
$env:TMP=$env:TEMP
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sdk='obj\sdk'
$webview='1.0.3719.77'
if(!(Test-Path -LiteralPath .\obj\webview.zip)){
    Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$webview/microsoft.web.webview2.$webview.nupkg" -OutFile .\obj\webview.zip
}
if((Get-FileHash -LiteralPath .\obj\webview.zip).Hash -ne '2F6BE3A10A1A8D6D1FDE986AF4131DAB344F8181FFFE75590824E0F4B037ED73'){throw 'WebView2 SDK SHA256 校验失败'}
if(!(Test-Path -LiteralPath $sdk)){Expand-Archive -LiteralPath .\obj\webview.zip -DestinationPath $sdk}
if(!(Test-Path -LiteralPath .\obj\uia.zip)){
    Invoke-WebRequest -Uri 'https://api.nuget.org/v3-flatcontainer/interop.uiautomationclient/10.19041.0/interop.uiautomationclient.10.19041.0.nupkg' -OutFile .\obj\uia.zip
}
if((Get-FileHash -LiteralPath .\obj\uia.zip).Hash -ne '0D2ED17DB2CB13A262F0580AB992DB87577651C25A9899053DF4114B4D9FF3B1'){throw 'UI Automation SDK SHA256 校验失败'}
if(!(Test-Path -LiteralPath .\obj\uia)){Expand-Archive -LiteralPath .\obj\uia.zip -DestinationPath .\obj\uia}
if(!(Test-Path -LiteralPath .\node_modules)){
    npm.cmd ci --no-audit --no-fund --ignore-scripts
    if($LASTEXITCODE){throw '依赖安装失败'}
}
$pack="obj\package"
New-Item -ItemType Directory -Path $pack -Force | Out-Null
npm.cmd run icons
if($LASTEXITCODE){throw '图标打包失败'}
if(!$NativeOnly){
    npm.cmd run worker
    if($LASTEXITCODE){throw 'Pi 打包失败'}
    npm.cmd run search
    if($LASTEXITCODE){throw '网页搜索组件打包失败'}
    npm.cmd run ui
    if($LASTEXITCODE){throw '界面打包失败'}
}
Copy-Item -LiteralPath .\obj\reader.mjs,"$sdk\LICENSE.txt","$sdk\NOTICE.txt","$sdk\runtimes\win-x64\native\WebView2Loader.dll" -Destination $pack -Force
Copy-Item -LiteralPath .\obj\search.mjs -Destination $pack -Force
foreach($module in '@modelcontextprotocol/client','@modelcontextprotocol/core','eventsource-parser','eventsource','@opentelemetry/api','pkce-challenge','jose'){
    $license=Get-ChildItem -LiteralPath ".\node_modules\$module" -File -Filter 'LICENSE*' | Select-Object -First 1
    $name=$module.Replace('/','-')
    Copy-Item -LiteralPath $license.FullName -Destination "$pack\$name-LICENSE.txt" -Force
}
Copy-Item -LiteralPath .\obj\uia\LICENSE.txt -Destination "$pack\UIAutomation.LICENSE.txt" -Force
Copy-Item -LiteralPath .\notices\Pi-LICENSE.txt -Destination $pack -Force
foreach($module in @('openai','zod','lucide','katex')){
    Copy-Item -LiteralPath ".\node_modules\$module\LICENSE" -Destination "$pack\$module-LICENSE.txt" -Force
}
foreach($module in @('core','mermaid-base','diagram-flowchart')){
    Copy-Item -LiteralPath ".\node_modules\@mermaid-js\$module\LICENSE" -Destination "$pack\mermaid-$module-LICENSE.txt" -Force
}
$libs='Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll'
foreach($lib in $libs){Copy-Item -LiteralPath "$sdk\lib\net462\$lib" -Destination $pack -Force}
Add-Type -AssemblyName System.IO.Compression.FileSystem
if(Test-Path -LiteralPath .\obj\assets.zip){Remove-Item -LiteralPath .\obj\assets.zip}
[System.IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path $pack).Path,(Join-Path $PSScriptRoot 'obj\assets.zip'))
if(!$NativeOnly -or !(Test-Path -LiteralPath .\obj\ocr.zip)){& .\core\package-ocr.ps1}
$refs='System.Web.Extensions','System.Security','System.Drawing','System.Windows.Forms','System.IO.Compression','System.IO.Compression.FileSystem' | ForEach-Object {"/r:$framework\$_.dll"}
$refs+="/r:$framework\System.Net.Http.dll"
$contracts='obj\contracts.zip'
if(!(Test-Path -LiteralPath $contracts)){
    Invoke-WebRequest -Uri 'https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.contracts/10.0.19041.2/microsoft.windows.sdk.contracts.10.0.19041.2.nupkg' -OutFile $contracts
}
if((Get-FileHash -LiteralPath $contracts).Hash -ne '379B663EA3EBAA7DF78B2B2666190BBBABE5E11B221428C503C49C09310C7F78'){throw 'Windows SDK Contracts 校验失败'}
if(!(Test-Path -LiteralPath .\obj\contracts)){Expand-Archive -LiteralPath $contracts -DestinationPath .\obj\contracts}
$refs+='System.Runtime','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime','System.Collections' | ForEach-Object {"/r:$framework\$_.dll"}
$refs+='Windows','Windows.Foundation.FoundationContract','Windows.Foundation.UniversalApiContract' | ForEach-Object {"/r:obj\contracts\ref\netstandard2.0\$_.winmd"}
$refs+='/link:obj\uia\lib\net45\Interop.UIAutomationClient.dll'
$refs+=$libs | ForEach-Object {"/r:$pack\$_"}
$parameters=@('/nologo','/codepage:65001','/optimize+','/platform:x64','/win32manifest:native\app.manifest','/win32icon:obj\reader.ico','/resource:obj\assets.zip,assets.zip')+$refs
$parameters+='/resource:obj\ocr.zip,ocr.zip'
# 校验值随程序一起编译。启动时可以直接核对本机文件。
foreach($archive in 'assets.zip','ocr.zip'){
    $hashes=[ordered]@{}
    $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path ".\obj\$archive").Path)
    try{
        foreach($entry in $zip.Entries){
            if(!$entry.Name){continue}
            $stream=$entry.Open()
            try{$hashes.Add($entry.FullName,(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash)}
            finally{$stream.Dispose()}
        }
    }finally{$zip.Dispose()}
    $hashes | ConvertTo-Json -Compress | Set-Content -LiteralPath ".\obj\$archive.json" -Encoding utf8NoBOM
    $parameters+="/resource:obj\$archive.json,$archive.json"
}
& "$framework\csc.exe" $parameters /target:winexe /out:bin\句读.exe .\native\*.cs
if($LASTEXITCODE){throw 'Windows 应用编译失败'}
& "$framework\csc.exe" $parameters /define:INCLUDED_NODE /target:winexe /out:bin\JuDu.exe .\native\*.cs
if($LASTEXITCODE){throw '安装版应用编译失败'}
if($TestHost){
    & "$framework\csc.exe" $parameters /target:exe /main:JuDu.DesktopTest /out:obj\DesktopTest.exe .\native\*.cs .\tests\*.cs
    if($LASTEXITCODE){throw '桌面测试程序编译失败'}
}
Get-Item -LiteralPath .\bin\句读.exe | Select-Object Name,Length
