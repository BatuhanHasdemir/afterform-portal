param(
    [Parameter(Mandatory)]
    [string]$Directory
)

$ErrorActionPreference = 'Stop'
$secretDirectory = [IO.Path]::GetFullPath($Directory)
if (Test-Path -LiteralPath $secretDirectory) {
    throw 'Use a fresh secret directory. Existing credentials are preserved.'
}

$created = New-Item -ItemType Directory -Path $secretDirectory
if ($IsWindows) {
    $acl = Get-Acl -LiteralPath $created.FullName
    $acl.SetAccessRuleProtection($true, $false)
    $principals = [Security.Principal.WindowsIdentity]::GetCurrent().User,
        [Security.Principal.SecurityIdentifier]::new('S-1-5-18')
    foreach ($principal in $principals) {
        $rule = [Security.AccessControl.FileSystemAccessRule]::new(
            $principal, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow')
        $acl.AddAccessRule($rule)
    }
    Set-Acl -LiteralPath $created.FullName -AclObject $acl
}
else {
    [IO.File]::SetUnixFileMode($created.FullName, 'UserRead,UserWrite,UserExecute')
}

foreach ($name in 'root-password.txt', 'migration-password.txt', 'app-password.txt', 'csrf-key.txt') {
    $path = Join-Path $created.FullName $name
    $stream = [IO.File]::Open($path, 'CreateNew', 'Write', 'None')
    try {
        $bytes = [Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
        $encoded = [Convert]::ToHexStringLower($bytes)
        $stream.Write([Text.Encoding]::ASCII.GetBytes($encoded))
    }
    finally {
        $stream.Dispose()
    }
    if (-not $IsWindows) {
        # The containing 0700 directory protects local access; the secret bind mount
        # remains readable by the designated non-root container user.
        [IO.File]::SetUnixFileMode($path, 'UserRead,UserWrite,GroupRead,OtherRead')
    }
}
Write-Output 'Created private AFTER/FORM database and CSRF secret files.'
