# PreToolUse hook: stops Claude Code from reading or writing .env files (.env.example is allowed).
# Exit code 2 blocks the tool call and shows the message on stderr to Claude.
# It guards against accidental access; it is not a sandbox.

$ErrorActionPreference = 'Stop'

function Stop-ToolCall([string]$Reason) {
    [Console]::Error.WriteLine("Blocked: $Reason Use .env.example, or ask the user to do this step.")
    exit 2
}

try {
    $call = [Console]::In.ReadToEnd() | ConvertFrom-Json
    $toolInput = $call.tool_input

    # File tools: look at the target path only, so that other files may mention ".env".
    foreach ($path in @($toolInput.file_path, $toolInput.path)) {
        if (-not $path) { continue }

        $leaf = ($path -split '[\\/]')[-1]

        if ($leaf -match '^\.env($|[.:\s])' -and $leaf -ne '.env.example') {
            Stop-ToolCall ".env files hold local secrets."
        }
    }

    # ".env" not followed by ".example", or a wildcard that could expand to it, such as ".e*".
    $envReference = '(?<![A-Za-z0-9_])\.(env(?!\.example)(?![A-Za-z0-9_])|e[n]?[*?\[])'

    foreach ($text in @($toolInput.command, $toolInput.glob)) {
        if ($text -and $text -match $envReference) {
            Stop-ToolCall "the call refers to a .env file."
        }
    }

    # These print the values taken from .env without naming the file.
    $command = $toolInput.command

    if ($command -match '\bdocker[ -]compose\b[^|;&]*\sconfig\b' -and $command -notmatch '\s(-q|--quiet)\b') {
        Stop-ToolCall "'docker compose config' prints the secrets (only --quiet is allowed)."
    }

    if ($command -match '\bdocker\s+(container\s+)?inspect\b') {
        Stop-ToolCall "'docker inspect' prints the container environment, password included."
    }

    exit 0
}
catch {
    # Fail closed: a call that cannot be checked is not allowed.
    Stop-ToolCall "the .env hook could not check this call ($($_.Exception.Message))."
}
