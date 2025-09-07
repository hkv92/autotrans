# PowerShell script to remove "// Debug removed" lines from authdialog.cpp
$filePath = "src/authdialog.cpp"

# Read the file content line by line
$lines = Get-Content $filePath

# Filter out lines containing "// Debug removed"
$filteredLines = $lines | Where-Object { $_ -notmatch '^\s*// Debug removed\s*$' }

# Write back to file
Set-Content $filePath $filteredLines

Write-Host "All '// Debug removed' lines removed from $filePath"
