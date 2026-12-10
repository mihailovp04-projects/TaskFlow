param(
    [Parameter(Mandatory = $true)]
    [string] $Password,
    [string] $Api = "http://localhost:5080",
    [string] $AnnaEmail = "anna@test.md",
    [string] $MihaiEmail = "mihai@test.md"
)

$ErrorActionPreference = "Stop"

function Send-Json([string] $Method, [string] $Path, $Body, $Headers) {
    $json = $Body | ConvertTo-Json -Depth 5
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    Invoke-RestMethod -Method $Method -Uri "$Api$Path" -Headers $Headers -ContentType "application/json; charset=utf-8" -Body $bytes
}

function Register-User([string] $Email) {
    try {
        Send-Json "Post" "/api/auth/register" @{ email = $Email; password = $Password } @{} | Out-Null
        Write-Host "Registered $Email"
    }
    catch {
        Write-Host "$Email already exists, registration skipped"
    }
}

function Get-AuthHeaders([string] $Email) {
    $login = Send-Json "Post" "/api/auth/login" @{ email = $Email; password = $Password } @{}
    return @{ Authorization = "Bearer $($login.accessToken)" }
}

function Format-Date([int] $Days) {
    return (Get-Date).ToUniversalTime().Date.AddDays($Days).AddHours(12).ToString("yyyy-MM-ddTHH:mm:ssZ")
}

Register-User $AnnaEmail
Register-User $MihaiEmail

$anna = Get-AuthHeaders $AnnaEmail

$current = Invoke-RestMethod -Uri "$Api/api/tasks?pageSize=1" -Headers $anna
if ($current.totalCount -gt 0) {
    Write-Host "Anna already has $($current.totalCount) tasks, seed skipped"
    exit 0
}

$projects = @{}
foreach ($p in @(
        @{ key = "A"; name = "Клиент A"; description = "Сайт и рекламная кампания" },
        @{ key = "B"; name = "Клиент B"; description = "Мобильное приложение" })) {
    $existing = @(Invoke-RestMethod -Uri "$Api/api/projects" -Headers $anna) | Where-Object { $_.name -eq $p.name }
    if ($existing) {
        $projects[$p.key] = $existing[0].id
    }
    else {
        $created = Send-Json "Post" "/api/projects" @{ name = $p.name; description = $p.description } $anna
        $projects[$p.key] = $created.id
    }
}

$tagIds = @{}
foreach ($tagName in @("urgent", "client")) {
    try {
        $tag = Send-Json "Post" "/api/tags" @{ name = $tagName } $anna
    }
    catch {
        $tag = @(Invoke-RestMethod -Uri "$Api/api/tags" -Headers $anna) | Where-Object { $_.name -eq $tagName } | Select-Object -First 1
    }
    $tagIds[$tagName] = $tag.id
}

$tasks = @(
    @{ title = "Квартальный отчёт";            priority = "High";     project = "A"; due = -3;    status = "InProgress"; tags = @("urgent", "client") },
    @{ title = "Оплатить хостинг";             priority = "Critical"; project = $null; due = -1;  status = "Todo";       tags = @("urgent") },
    @{ title = "Согласовать договор";          priority = "Medium";   project = "B"; due = -6;    status = "Todo";       tags = @("client") },
    @{ title = "Подготовить макет главной";    priority = "High";     project = "A"; due = 1;     status = "InProgress"; tags = @("client") },
    @{ title = "Написать тексты для лендинга"; priority = "Medium";   project = "A"; due = 3;     status = "Todo";       tags = @() },
    @{ title = "Настроить рекламу";            priority = "High";     project = "A"; due = 5;     status = "Todo";       tags = @("client") },
    @{ title = "Собрать отзывы клиентов";      priority = "Low";      project = "A"; due = 10;    status = "Todo";       tags = @() },
    @{ title = "Обновить логотип";             priority = "Low";      project = "A"; due = $null; status = "Done";       tags = @() },
    @{ title = "Отчёт по рекламе за ноябрь";   priority = "Medium";   project = "A"; due = 7;     status = "Todo";       tags = @() },
    @{ title = "Экран входа";                  priority = "Critical"; project = "B"; due = 2;     status = "InProgress"; tags = @("urgent") },
    @{ title = "Push-уведомления";             priority = "High";     project = "B"; due = 6;     status = "Todo";       tags = @() },
    @{ title = "Тёмная тема";                  priority = "Low";      project = "B"; due = $null; status = "Todo";       tags = @() },
    @{ title = "Публикация в магазине";        priority = "High";     project = "B"; due = 14;    status = "Todo";       tags = @("client") },
    @{ title = "Исправить падение на Android"; priority = "Critical"; project = "B"; due = 1;     status = "Todo";       tags = @("urgent") },
    @{ title = "Экран профиля";                priority = "Medium";   project = "B"; due = 8;     status = "Todo";       tags = @() },
    @{ title = "Настроить аналитику";          priority = "Medium";   project = "B"; due = $null; status = "Done";       tags = @() },
    @{ title = "Обновить резюме";              priority = "Medium";   project = $null; due = 4;   status = "Todo";       tags = @() },
    @{ title = "Прочитать главу про EF Core";  priority = "Low";      project = $null; due = $null; status = "InProgress"; tags = @() },
    @{ title = "Записаться к стоматологу";     priority = "Medium";   project = $null; due = 9;   status = "Todo";       tags = @() },
    @{ title = "Купить подарок маме";          priority = "High";     project = $null; due = 12;  status = "Todo";       tags = @() },
    @{ title = "Продлить домен";               priority = "High";     project = $null; due = $null; status = "Done";     tags = @() },
    @{ title = "Разобрать почту";              priority = "Low";      project = $null; due = $null; status = "Todo";     tags = @() },
    @{ title = "Сдать показания счётчиков";    priority = "Medium";   project = $null; due = 2;   status = "Done";       tags = @() },
    @{ title = "Годовой отчёт по налогам";     priority = "Critical"; project = $null; due = 20;  status = "Todo";       tags = @() },
    @{ title = "Подготовить презентацию";      priority = "High";     project = $null; due = 1;   status = "InProgress"; tags = @() }
)

foreach ($t in $tasks) {
    $projectId = $null
    if ($t.project) { $projectId = $projects[$t.project] }

    $body = @{ title = $t.title; priority = $t.priority; projectId = $projectId }
    if ($null -ne $t.due -and $t.due -ge 0) { $body.dueDate = Format-Date $t.due }

    $created = Send-Json "Post" "/api/tasks" $body $anna

    if ($null -ne $t.due -and $t.due -lt 0) {
        $update = @{ title = $t.title; priority = $t.priority; projectId = $projectId; dueDate = (Format-Date $t.due) }
        Send-Json "Put" "/api/tasks/$($created.id)" $update $anna | Out-Null
    }

    if ($t.status -ne "Todo") {
        Send-Json "Patch" "/api/tasks/$($created.id)/status" @{ status = $t.status } $anna | Out-Null
    }

    if ($t.tags.Count -gt 0) {
        $ids = @($t.tags | ForEach-Object { $tagIds[$_] })
        Send-Json "Put" "/api/tasks/$($created.id)/tags" @{ tagIds = $ids } $anna | Out-Null
    }

    Write-Host "Created: $($t.title)"
}

$dashboard = Invoke-RestMethod -Uri "$Api/api/dashboard" -Headers $anna
Write-Host ""
Write-Host "Anna: total $($dashboard.total), overdue $($dashboard.overdue)"
