$ErrorActionPreference = 'Stop'

$ErrorActionPreference = 'Stop'
$questionsFile = 'D:/Project/Vitale/scripts/chat_test_questions.txt'
$payloadDir   = 'D:/Project/Vitale/scripts/chat_payloads'
$logFile      = 'D:/Project/Vitale/chat_test_results.txt'

New-Item -ItemType Directory -Force -Path $payloadDir | Out-Null
"# Chatbot test (clean DB) $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" | Out-File $logFile -Encoding utf8
"" | Out-File $logFile -Append -Encoding utf8

$questions = Get-Content $questionsFile -Encoding UTF8 | Where-Object { $_.Trim() -ne '' }

function SavePayload([string]$text, [string]$path) {
    $sb = [System.Text.StringBuilder]::new(256)
    [void]$sb.Append('{"message":"')
    foreach ($ch in $text.ToCharArray()) {
        $code = [int]$ch
        switch ($ch) {
            '"'  { [void]$sb.Append('\"'); continue }
            '\'  { [void]$sb.Append('\\'); continue }
            "`n" { [void]$sb.Append('\n'); continue }
            "`r" { [void]$sb.Append('\r'); continue }
            "`t" { [void]$sb.Append('\t'); continue }
            default {
                if ($code -lt 0x20) { [void]$sb.AppendFormat('\u{0:x4}', $code) }
                else { [void]$sb.Append($ch) }
            }
        }
    }
    [void]$sb.Append('","language":"vi"}')
    $utf8 = [System.Text.UTF8Encoding]::new($false)
    [System.IO.File]::WriteAllText($path, $sb.ToString(), $utf8)
}

function Truncate-GuestQuota {
    docker exec vitale_db psql -U postgres -d vitale_db -c 'TRUNCATE guest_chat_usages;' 2>&1 | Out-Null
}

function Ask([string]$question, [int]$index, [string]$logPath) {
    $payloadPath = Join-Path $payloadDir ("q$index.json")
    SavePayload $question $payloadPath

    "=========================================="  | Out-File $logPath -Append -Encoding utf8
    "Q$index : $question"                          | Out-File $logPath -Append -Encoding utf8
    "=========================================="  | Out-File $logPath -Append -Encoding utf8

    try {
        $response = Invoke-WebRequest -Method POST `
            -Uri 'http://localhost:5000/api/v1/chat/message' `
            -Headers @{ 'Content-Type' = 'application/json; charset=utf-8' } `
            -InFile $payloadPath `
            -ContentType 'application/json; charset=utf-8' `
            -UseBasicParsing `
            -TimeoutSec 120
        $code = $response.StatusCode
        $body = $response.Content
        "[HTTP $code]" | Out-File $logPath -Append -Encoding utf8
        try {
            $obj = $body | ConvertFrom-Json
            $ans = [string]$obj.message
            if ($ans.Length -gt 700) { $ans = $ans.Substring(0, 700) + '...[truncated ' + $obj.message.Length + ' chars total]' }
            "[Answer $($obj.message.Length) chars]" | Out-File $logPath -Append -Encoding utf8
            $ans | Out-File $logPath -Append -Encoding utf8
        } catch {
            "[unparseable body]" | Out-File $logPath -Append -Encoding utf8
            $body.Substring(0, [Math]::Min(400, $body.Length)) | Out-File $logPath -Append -Encoding utf8
        }
    } catch {
        "ERR: $($_.Exception.Message)" | Out-File $logPath -Append -Encoding utf8
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            "Body: $($reader.ReadToEnd())" | Out-File $logPath -Append -Encoding utf8
        }
    }
    "" | Out-File $logPath -Append -Encoding utf8
}

for ($i = 0; $i -lt $questions.Count; $i++) {
    # Reset quota before every question (limit is 2; truncate is cheap)
    Truncate-GuestQuota
    Ask $questions[$i] ($i + 1) $logFile
}

Write-Host "Done. Log: $logFile"
