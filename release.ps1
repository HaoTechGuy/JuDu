param([switch]$UseBuiltFiles)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
Set-Location -LiteralPath $PSScriptRoot
New-Item -ItemType Directory -Path 'obj','obj\engine','release' -Force|Out-Null
$env:TEMP=(Resolve-Path .\obj).Path
$env:TMP=$env:TEMP
$version=(Get-Content -LiteralPath .\package.json -Raw | ConvertFrom-Json).version
function Get-ReleaseResource([string]$Uri,[string]$Path,[string]$Hash) {
    if(!(Test-Path -LiteralPath $Path)){
        Invoke-WebRequest -Uri $Uri -OutFile $Path
    }
    if((Get-FileHash -LiteralPath $Path).Hash -ne $Hash){throw "文件校验失败 $Path"}
}
function Assert-ReleaseTool([string]$Name){
    if($LASTEXITCODE){throw "$Name 退出，状态码为 $LASTEXITCODE"}
}
if(!$UseBuiltFiles){
    & .\build.ps1
    npm.cmd run check
    Assert-ReleaseTool 'ESLint'
    npm.cmd test
    Assert-ReleaseTool '单元测试'
    npm.cmd audit --audit-level=high
    Assert-ReleaseTool 'npm audit'
}
foreach($app in @('bin\JuDu.exe','bin\句读.exe')){
    if((Get-Item -LiteralPath $app).VersionInfo.ProductVersion -ne $version){throw "版本信息与 package.json 不一致 $app"}
}
Get-ReleaseResource 'https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip' '.\obj\wix.zip' '6AC824E1642D6F7277D0ED7EA09411A508F6116BA6FAE0AA5F2C7DAA2FF43D31'
if(!(Test-Path -LiteralPath .\obj\wix)){Expand-Archive -LiteralPath .\obj\wix.zip -DestinationPath .\obj\wix}
$nodeHash='9A4EB5F1C29C6A2E93852EAD46B999E284A6A5CA8BAB4D4E241D587D025A52DE'
$installed=(Get-Command node.exe).Source
if((Get-FileHash -LiteralPath $installed).Hash -eq $nodeHash){Copy-Item -LiteralPath $installed -Destination .\obj\engine\node.exe -Force}
Get-ReleaseResource 'https://nodejs.org/dist/v24.18.0/win-x64/node.exe' '.\obj\engine\node.exe' $nodeHash
Get-ReleaseResource 'https://raw.githubusercontent.com/nodejs/node/v24.18.0/LICENSE' '.\obj\node-license.txt' '148EACF7863EF4329224A29398623077200A27194AA075569FAF4A0A85566CA5'
$installer="release\JuDu-$version-x64.msi"
& .\obj\wix\candle.exe -nologo "-dVersion=$version" -out obj\JuDu.wixobj installer\JuDu.wxs
Assert-ReleaseTool 'WiX Candle'
& .\obj\wix\light.exe -nologo -ext .\obj\wix\WixUIExtension.dll -cultures:zh-CN -out $installer -spdb obj\JuDu.wixobj
Assert-ReleaseTool 'WiX Light'
$auditDir="obj\extract-$([guid]::NewGuid().ToString('N'))"
& .\obj\wix\dark.exe -nologo $installer -x $auditDir -o obj\verified.wxs
Assert-ReleaseTool 'WiX Dark'
foreach($file in @{'AppFile'='bin\JuDu.exe';'Node'='obj\engine\node.exe';'Help'='docs\使用说明.md'}.GetEnumerator()){
    $inside=Join-Path $auditDir "File\$($file.Key)"
    if((Get-FileHash -LiteralPath $inside).Hash -ne (Get-FileHash -LiteralPath $file.Value).Hash){throw "安装包内容有误 $inside"}
}
Copy-Item -LiteralPath .\bin\句读.exe -Destination .\release -Force
Copy-Item -LiteralPath .\docs\使用说明.md -Destination .\release\使用说明.md -Force
Compress-Archive -LiteralPath .\bin\句读.exe,.\docs\使用说明.md -DestinationPath "release\JuDu-$version-portable.zip" -Force
Compress-Archive -LiteralPath .\web,.\native,.\core,.\tests,.\notices,.\branding,.\README.md,.\package.json,.\package-lock.json,.\build.ps1,.\release.ps1,.\vite.config.js,.\eslint.config.js,.\.gitignore,.\installer,.\docs,.\.github -DestinationPath "release\JuDu-$version-source.zip" -Force
Get-ChildItem .\release -File | Where-Object Name -ne 'SHA256SUMS.txt' | Sort-Object Name |
    ForEach-Object {"$((Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant())  $($_.Name)"} |
    Set-Content -LiteralPath .\release\SHA256SUMS.txt -Encoding utf8NoBOM
Get-ChildItem .\release | Select-Object Name,Length
