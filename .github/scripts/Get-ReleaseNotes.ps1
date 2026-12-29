$ErrorActionPreference = 'Stop'

# Read Markdown as data. Never interpolate the PR body into a shell command.
$payload = Get-Content -LiteralPath $env:GITHUB_EVENT_PATH -Raw -Encoding utf8 | ConvertFrom-Json
$body = [string]$payload.pull_request.body
$notes = ($body -replace '(?s)<!--.*?-->', '').Trim()
if ($notes -notmatch '(?m)^#{1,6}[ \t]+\S' -or $notes -notmatch '(?m)^[ \t]*[-*+][ \t]+\S') {
    throw 'Fill in the PR description with a Markdown heading and at least one list item.'
}

return $notes
