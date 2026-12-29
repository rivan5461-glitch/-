$ErrorActionPreference = 'Stop'

# Read Markdown as data. Never interpolate the PR body into a shell command.
$payload = Get-Content -LiteralPath $env:GITHUB_EVENT_PATH -Raw -Encoding utf8 | ConvertFrom-Json
$body = [string]$payload.pull_request.body
$notes = ($body -replace '(?s)<!--.*?-->', '').Trim()
if ([string]::IsNullOrWhiteSpace($notes)) {
    $notes = [string]$payload.pull_request.title
}

return $notes
