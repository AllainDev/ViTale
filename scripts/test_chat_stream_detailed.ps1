$ErrorActionPreference = 'Stop'

$utf8 = [System.Text.UTF8Encoding]::new($false)
$outputLines = @()

function Save-Payload([string]$text, [string]$path) {
    $sb = [System.Text.StringBuilder]::new(128)
    [void]$sb.Append('{"message":"')
    foreach ($ch in $text.ToCharArray()) {
        $code = [int]$ch
        if ($code -lt 0x20) { [void]$sb.AppendFormat('\u{0:x4}', $code) }
        elseif ($ch -eq '"') { [void]$sb.Append('\"') }
        elseif ($ch -eq '\') { [void]$sb.Append('\\') }
        else { [void]$sb.Append($ch) }
    }
    [void]$sb.Append('","language":"vi"}')
    [System.IO.File]::WriteAllText($path, $sb.ToString(), $utf8)
}

function Reset-Quota {
    docker exec vitale_db psql -U postgres -d vitale_db -c 'TRUNCATE guest_chat_usages;' 2>&1 | Out-Null
}

function Test-Stream([string]$question, [int]$idx) {
    Reset-Quota
    $payloadPath = "D:/Project/Vitale/scripts/test_stream_q$idx.json"
    Save-Payload $question $payloadPath

    $logPath = "D:/Project/Vitale/chat_stream_q${idx}.log"
    $reportPath = "D:/Project/Vitale/chat_stream_q${idx}_report.txt"

    Write-Host ""
    Write-Host "===== Q$idx ====="
    Write-Host "Q: $question"

    $content = ''
    $eventCount = 0
    $firstDeltaAt = $null
    $lastDeltaAt = $null
    $deltaSizes = @()
    $events = @()
    $start = [System.Diagnostics.Stopwatch]::StartNew()

    try {
        $body = Get-Content $payloadPath -Raw
        $response = Invoke-WebRequest -Method POST `
            -Uri 'http://localhost:5000/api/v1/chat/stream' `
            -Headers @{ 'Content-Type' = 'application/json; charset=utf-8'; 'Accept' = 'text/event-stream' } `
            -Body $body `
            -UseBasicParsing `
            -TimeoutSec 120 `
            -DisableKeepAlive

        # Parse SSE events from response
        $stream = $response.Content
        $start.Stop()

        foreach ($line in $stream -split "`n") {
            if ($line -match '^data: (.+)$') {
                $data = $Matches[1]
                try {
                    $obj = $data | ConvertFrom-Json
                    $events += $obj.event
                    if ($obj.event -eq 'content' -and $obj.delta) {
                        $now = [System.Diagnostics.Stopwatch]::GetTimestamp()
                        $deltaSizes += $obj.delta.Length
                        if (-not $firstDeltaAt) { $firstDeltaAt = $start.ElapsedMilliseconds }
                        $lastDeltaAt = $start.ElapsedMilliseconds
                        $content += $obj.delta
                        $eventCount++
                    } elseif ($obj.event -eq 'reasoning') {
                        # skip reasoning events
                    } elseif ($obj.event -eq 'corrected_content') {
                        $content = $obj.content
                    } elseif ($obj.event -eq 'done') {
                        # final
                    } elseif ($obj.event -eq 'error') {
                        Write-Warning "Q$idx stream error: $($obj.message)"
                    }
                } catch {}
            }
        }
    } catch {
        $start.Stop()
        Write-Warning "Q$idx EXCEPTION: $($_.Exception.Message)"
    }

    # Stats
    $firstDeltaSec = if ($firstDeltaAt) { [math]::Round($firstDeltaAt / 1000, 2) } else { -1 }
    $totalSec = [math]::Round($start.ElapsedMilliseconds / 1000, 2)
    $avgDelta = if ($deltaSizes.Count -gt 0) { [math]::Round(($deltaSizes | Measure-Object -Average).Average, 1) } else { 0 }
    $minDelta = if ($deltaSizes.Count -gt 0) { ($deltaSizes | Measure-Object -Minimum).Minimum } else { 0 }
    $maxDelta = if ($deltaSizes.Count -gt 0) { ($deltaSizes | Measure-Object -Maximum).Maximum } else { 0 }

    # Save report
    $report = @"
=== Q$idx ===
Question: $question
Total time: ${totalSec}s
First delta at: ${firstDeltaSec}s
Number of content deltas: $eventCount
Avg delta size: $avgDelta chars
Min delta size: $minDelta
Max delta size: $maxDelta
Final content length: $($content.Length) chars

--- Final content (first 1200 chars) ---
$($content.Substring(0, [Math]::Min(1200, $content.Length)))

--- Last 400 chars ---
$($content.Substring([Math]::Max(0, $content.Length - 400)))

"@
    $utf8 = [System.Text.UTF8Encoding]::new($false)
    [System.IO.File]::WriteAllText($reportPath, $report, $utf8)

    Write-Host "Time: ${totalSec}s total, first delta @${firstDeltaSec}s"
    Write-Host "Deltas: $eventCount (avg $avgDelta, min $minDelta, max $maxDelta chars)"
    Write-Host "Final: $($content.Length) chars"
    Write-Host "Report: $reportPath"

    return $content
}

# Reset once
Reset-Quota

$questions = Get-Content 'D:/Project/Vitale/scripts/chat_test_questions.txt' -Encoding UTF8 |
    Where-Object { $_.Trim() -ne '' }

for ($i = 0; $i -lt $questions.Count; $i++) {
    Test-Stream $questions[$i] ($i + 1)
}

Write-Host "`nDone."
