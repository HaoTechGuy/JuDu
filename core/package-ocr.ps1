$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
function Get-RecognitionResource([string]$Name,[string]$Uri,[string]$Digest){
    $file=Join-Path 'obj' $Name
    if(!(Test-Path -LiteralPath $file)){
        Invoke-WebRequest -Uri $Uri -OutFile $file
    }
    if((Get-FileHash -LiteralPath $file).Hash -ne $Digest){throw "识别组件校验失败 $Name"}
}
Get-RecognitionResource 'ppocr_v6_small.zip' 'https://github.com/xushengfeng/eSearch-OCR/releases/download/4.0.0/ppocr_v6_small.zip' '2e36eb4c59f57cd53d2324665887c0b20f08fad7002e6b2237045a55d590fb92'
Get-RecognitionResource 'paddle-LICENSE.txt' 'https://raw.githubusercontent.com/PaddlePaddle/PaddleOCR/5cf92330404ea5860077b488557bdce2268e980e/LICENSE' '3840C5C0C61C294264D2DD77B8777BE6DDD90121EF4E0E64ABCD22EDEA581D6E'
Get-RecognitionResource 'ort-LICENSE' 'https://raw.githubusercontent.com/microsoft/onnxruntime/v1.31.1/LICENSE' '2F07C72751AED99790B8A4869CF2311DF85A860B22DED05FA22803587A48922C'
Get-RecognitionResource 'ort-ThirdPartyNotices.txt' 'https://raw.githubusercontent.com/microsoft/onnxruntime/v1.31.1/ThirdPartyNotices.txt' '143764B952FDB1A7C69CE653BFBA74A7744D6A8A573BFB73E235FBA356C83DE3'

$out='obj\ocr'
$modules=Join-Path $out 'node_modules'
$binding='bin\napi-v6\win32\x64'
New-Item -ItemType Directory -Path "$modules\onnxruntime-node\$binding","$modules\onnxruntime-node\dist","$modules\onnxruntime-common\dist\cjs" -Force|Out-Null
Expand-Archive -LiteralPath '.\obj\ppocr_v6_small.zip' -DestinationPath $out -Force
Copy-Item -LiteralPath '.\obj\paddle-LICENSE.txt','.\obj\ort-LICENSE','.\obj\ort-ThirdPartyNotices.txt','.\notices\paddleocr-js-LICENSE.txt' -Destination $out -Force
Copy-Item -LiteralPath '.\node_modules\pngjs\LICENSE' -Destination "$out\pngjs-LICENSE.txt" -Force
foreach($name in 'onnxruntime-node','onnxruntime-common'){
    Copy-Item -LiteralPath "node_modules\$name\package.json" -Destination "$modules\$name" -Force
}
foreach($file in 'onnxruntime.dll','onnxruntime_binding.node'){
    Copy-Item -LiteralPath "node_modules\onnxruntime-node\$binding\$file" -Destination "$modules\onnxruntime-node\$binding" -Force
}
Get-ChildItem -LiteralPath 'node_modules\onnxruntime-node\dist' -Filter '*.js' -File|Copy-Item -Destination "$modules\onnxruntime-node\dist" -Force
Get-ChildItem -LiteralPath 'node_modules\onnxruntime-common\dist\cjs'|Copy-Item -Destination "$modules\onnxruntime-common\dist\cjs" -Recurse -Force
npm.cmd run ocr
if($LASTEXITCODE){throw '文字识别程序打包失败'}
$target=Join-Path (Get-Location).Path 'obj\ocr.zip'
if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target}
[System.IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path -LiteralPath $out).Path,$target)
