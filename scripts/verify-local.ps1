$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5088'
$root = Split-Path -Parent $PSScriptRoot

function Get-StatusCode($errorRecord) {
    if ($errorRecord.Exception.Response) {
        return [int]$errorRecord.Exception.Response.StatusCode
    }
    return -1
}

function Invoke-Json($method, $url, $user, $body) {
    $headers = @{}
    if ($user) { $headers['X-User-Id'] = $user }
    try {
        if ($null -eq $body) {
            $response = Invoke-WebRequest -Method $method -Uri $url -Headers $headers -UseBasicParsing
        }
        else {
            $response = Invoke-WebRequest -Method $method -Uri $url -Headers $headers -Body $body -ContentType 'application/json' -UseBasicParsing
        }
        return @{ Status = [int]$response.StatusCode; Content = $response.Content }
    }
    catch {
        return @{ Status = (Get-StatusCode $_); Content = $_.ErrorDetails.Message }
    }
}

function Invoke-Upload($url, $user, $filePath) {
    $output = & curl.exe -s -w "`n%{http_code}" -H "X-User-Id: $user" -F "file=@$filePath;type=application/pdf" $url
    $lines = $output -split "`n"
    $status = [int]$lines[-1]
    $content = ($lines[0..($lines.Length - 2)] -join "`n")
    return @{ Status = $status; Content = $content }
}

$health = Invoke-Json GET "$base/health" $null $null
Write-Host "HEALTH $($health.Status)"

$me = Invoke-Json GET "$base/api/current-user" 'editor.alderwyn' $null
Write-Host "ME $($me.Status)"

$anon = Invoke-Json GET "$base/api/submissions" $null $null
Write-Host "ANON $($anon.Status)"

$create = Invoke-Json POST "$base/api/submissions" 'editor.alderwyn' '{"title":"Local Alderwyn brief"}'
Write-Host "CREATE $($create.Status)"
$id = ($create.Content | ConvertFrom-Json).id

$upload = Invoke-Upload "$base/api/submissions/$id/document" 'editor.alderwyn' (Join-Path $root 'samples\alderwyn-decision-v1.pdf')
Write-Host "UPLOAD $($upload.Status)"

$assign = Invoke-Json PUT "$base/api/submissions/$id/reviewer" 'editor.alderwyn' '{"reviewerId":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2"}'
Write-Host "ASSIGN $($assign.Status)"

$submit = Invoke-Json POST "$base/api/submissions/$id/decision/submit" 'editor.alderwyn' $null
Write-Host "SUBMIT $($submit.Status)"

$jonas = Invoke-Json POST "$base/api/submissions/$id/decision/approve" 'reviewer.alderwyn.jonas' $null
Write-Host "UNASSIGNED_APPROVE $($jonas.Status)"

$cross = Invoke-Json GET "$base/api/submissions/$id" 'editor.brindara' $null
Write-Host "CROSS_COUNTRY $($cross.Status)"

$returned = Invoke-Json POST "$base/api/submissions/$id/decision/return" 'reviewer.alderwyn.maya' '{"comment":"Please add the annex."}'
Write-Host "RETURN $($returned.Status)"

$revise = Invoke-Upload "$base/api/submissions/$id/document" 'editor.alderwyn' (Join-Path $root 'samples\alderwyn-decision-v2.pdf')
Write-Host "REVISE $($revise.Status)"

$resubmit = Invoke-Json POST "$base/api/submissions/$id/decision/submit" 'editor.alderwyn' $null
$resubmitted = $resubmit.Content | ConvertFrom-Json
Write-Host "RESUBMIT $($resubmit.Status) snapshots=$($resubmitted.snapshots.Count)"

$approve = Invoke-Json POST "$base/api/submissions/$id/decision/approve" 'reviewer.alderwyn.maya' $null
$approved = $approve.Content | ConvertFrom-Json
Write-Host "APPROVE $($approve.Status) status=$($approved.status)"

$distribute = Invoke-Json POST "$base/api/submissions/$id/distribution" 'editor.alderwyn' '{"recipientName":"Alderwyn Ministry Desk","recipientEmail":"desk@alderwyn.example"}'
$distributed = $distribute.Content | ConvertFrom-Json
Write-Host "DISTRIBUTE $($distribute.Status) status=$($distributed.status)"

$audit = Invoke-Json GET "$base/api/submissions/$id/audit" 'editor.alderwyn' $null
$entries = $audit.Content | ConvertFrom-Json
Write-Host "AUDIT $($audit.Status) count=$($entries.Count)"

$reviewerCreate = Invoke-Json POST "$base/api/submissions" 'reviewer.alderwyn.maya' '{"title":"Should fail"}'
Write-Host "REVIEWER_CREATE $($reviewerCreate.Status)"
