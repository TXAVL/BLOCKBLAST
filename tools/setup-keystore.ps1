# Creates the release keystore once (outside the repository) and uploads it as GitHub secrets.
# The password is typed at the prompt and is never written to a file in the project.
param(
    [string]$Repo = 'TXAVL/BLOCKBLAST',
    [string]$Alias = 'txastudio',
    [string]$DName = 'CN=TXA STUDIO, O=TXA STUDIO, C=VN',
    [string]$KeystorePath = (Join-Path $HOME '.android-keys\blockblast.keystore')
)

$ErrorActionPreference = 'Stop'

foreach ($tool in 'keytool', 'gh') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "Khong tim thay '$tool' trong PATH."
    }
}

$secure = Read-Host -Prompt 'Mat khau keystore (toi thieu 6 ky tu)' -AsSecureString
$env:BB_KS_PASS = [System.Net.NetworkCredential]::new('', $secure).Password

try {
    if ($env:BB_KS_PASS.Length -lt 6) {
        throw 'Mat khau phai co it nhat 6 ky tu.'
    }

    if (Test-Path $KeystorePath) {
        # Never overwrite: a new key would stop updates from installing over the old app
        Write-Host "Dung keystore co san: $KeystorePath"
    }
    else {
        New-Item -ItemType Directory -Force (Split-Path $KeystorePath) | Out-Null
        keytool -genkeypair -keystore $KeystorePath -storetype PKCS12 -alias $Alias `
            -keyalg RSA -keysize 2048 -validity 10000 -dname $DName `
            '-storepass:env' BB_KS_PASS '-keypass:env' BB_KS_PASS
        if ($LASTEXITCODE -ne 0) { throw 'keytool tao keystore that bai.' }
        Write-Host "Da tao keystore: $KeystorePath"
    }

    keytool -list -keystore $KeystorePath -alias $Alias '-storepass:env' BB_KS_PASS
    if ($LASTEXITCODE -ne 0) { throw 'Sai mat khau hoac alias cua keystore co san.' }

    $values = [ordered]@{
        ANDROID_KEYSTORE_BASE64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($KeystorePath))
        ANDROID_KEYSTORE_PASS   = $env:BB_KS_PASS
        ANDROID_KEYALIAS_NAME   = $Alias
        ANDROID_KEYALIAS_PASS   = $env:BB_KS_PASS
    }

    foreach ($name in $values.Keys) {
        $values[$name] | gh secret set $name -R $Repo
        if ($LASTEXITCODE -ne 0) { throw "Khong dat duoc secret $name." }
    }

    Write-Host ''
    Write-Host "XONG. Hay sao luu file $KeystorePath va nho mat khau."
}
finally {
    Remove-Item Env:BB_KS_PASS -ErrorAction SilentlyContinue
}
