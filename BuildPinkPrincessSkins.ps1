param(
    [string]$SkinsRoot = (Join-Path ([Environment]::GetFolderPath("MyDocuments")) "Rainmeter\Skins\PinkPrincess"),
    [string]$PinkModeExePath = (Join-Path $PSScriptRoot "dist\PinkMode.exe")
)

$ErrorActionPreference = "Stop"
$utf8Bom = New-Object System.Text.UTF8Encoding($true)

function Write-RainmeterFile([string]$relativePath, [string]$content, [bool]$onlyIfMissing = $false) {
    $full = Join-Path $SkinsRoot $relativePath
    if ($onlyIfMissing -and (Test-Path $full)) {
        Write-Host "Preserved existing: $relativePath"
        return
    }
    $dir = Split-Path $full -Parent
    if (!(Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    [System.IO.File]::WriteAllText($full, $content.Replace("`r`n", "`n").Replace("`n", "`r`n"), $utf8Bom)
    Write-Host "Wrote: $relativePath ($((Get-Item $full).Length) bytes)"
}

# ==========================================================
# 1. FOUR COORDINATED LUXURY THEMES (Unified Glass Tokens)
# ==========================================================

$cherryVelvet = @'
[Variables]
ThemeName=Cherry Velvet
; Translucent dark cherry velvet glass
PanelFillTop=58,10,36,216
PanelFillBottom=22,5,16,226
PanelGloss=255,212,236,30
PanelGlow=255,82,162,68
PanelBorder=255,120,188,195
PanelBorderHover=255,178,220,245
PanelInnerFill=72,14,44,168
PanelInnerBorder=215,92,158,120

; Typography & Accents
Accent=255,95,172,255
AccentSoft=255,174,218,255
AccentDeep=195,38,112,255
AccentAlt=225,112,188,255
TextMain=255,234,245,255
TextSub=232,182,209,255
TextMuted=186,128,160,255
BarTrack=95,28,64,185
AlertWarm=255,122,122,255
SparkleColor=255,215,236
'@

$coquettePearl = @'
[Variables]
ThemeName=Coquette Pearl
; Soft pastel blush pearl glass
PanelFillTop=252,226,238,220
PanelFillBottom=238,198,218,228
PanelGloss=255,255,255,100
PanelGlow=255,192,220,88
PanelBorder=255,255,255,225
PanelBorderHover=238,120,178,245
PanelInnerFill=255,244,249,170
PanelInnerBorder=228,150,188,155

; Typography & Accents
Accent=218,74,142,255
AccentSoft=238,128,180,255
AccentDeep=172,48,108,255
AccentAlt=198,112,172,255
TextMain=84,26,56,255
TextSub=126,52,88,255
TextMuted=158,92,124,255
BarTrack=218,164,192,185
AlertWarm=210,62,82,255
SparkleColor=255,250,253
'@

$midnightRose = @'
[Variables]
ThemeName=Midnight Rose
; Deep plum obsidian glass with diamond orchid accents
PanelFillTop=34,14,44,220
PanelFillBottom=15,7,22,230
PanelGloss=235,205,255,24
PanelGlow=214,108,230,66
PanelBorder=216,128,222,188
PanelBorderHover=246,178,250,245
PanelInnerFill=48,20,62,170
PanelInnerBorder=170,98,185,120

; Typography & Accents
Accent=238,112,202,255
AccentSoft=244,182,240,255
AccentDeep=166,58,152,255
AccentAlt=174,132,245,255
TextMain=246,232,255,255
TextSub=210,184,230,255
TextMuted=156,126,180,255
BarTrack=68,34,88,190
AlertWarm=255,120,148,255
SparkleColor=238,215,255
'@

$strawberryMilk = @'
[Variables]
ThemeName=Strawberry Milk
; Creamy pastel strawberry glass
PanelFillTop=255,235,242,226
PanelFillBottom=255,212,226,234
PanelGloss=255,255,255,112
PanelGlow=255,152,188,85
PanelBorder=255,146,184,218
PanelBorderHover=235,72,126,245
PanelInnerFill=255,248,251,182
PanelInnerBorder=250,152,186,148

; Typography & Accents
Accent=235,72,126,255
AccentSoft=246,128,168,255
AccentDeep=192,42,96,255
AccentAlt=245,142,182,255
TextMain=102,24,52,255
TextSub=148,54,88,255
TextMuted=182,98,128,255
BarTrack=244,184,205,190
AlertWarm=215,52,72,255
SparkleColor=255,250,252
'@

Write-RainmeterFile "@Resources\Themes\CherryVelvet.inc" $cherryVelvet
Write-RainmeterFile "@Resources\Themes\CoquettePearl.inc" $coquettePearl
Write-RainmeterFile "@Resources\Themes\MidnightRose.inc" $midnightRose
Write-RainmeterFile "@Resources\Themes\StrawberryMilk.inc" $strawberryMilk
Write-RainmeterFile "@Resources\ActiveTheme.inc" $cherryVelvet $true

# ==========================================================
# 2. LOCAL LUA SCRIPTS (Theme Switcher, Media Reader, To-Do)
# ==========================================================

$themeSwitcherLua = @'
-- Cycles through all 4 coordinated PinkPrincess themes in 1 click!
local themes = {
    { id = 'CherryVelvet',   file = 'CherryVelvet.inc',   name = 'Cherry Velvet' },
    { id = 'CoquettePearl',  file = 'CoquettePearl.inc',  name = 'Coquette Pearl' },
    { id = 'MidnightRose',   file = 'MidnightRose.inc',   name = 'Midnight Rose' },
    { id = 'StrawberryMilk', file = 'StrawberryMilk.inc', name = 'Strawberry Milk' }
}

function Initialize()
    resPath = SKIN:GetVariable('@')
end

local function findCurrentIndex()
    local cur = SKIN:GetVariable('ThemeName') or ''
    for i, t in ipairs(themes) do
        if string.lower(t.name) == string.lower(cur) then
            return i
        end
    end
    return 1
end

local function applyIndex(idx)
    local chosen = themes[idx]
    local srcPath = resPath .. 'Themes\\' .. chosen.file
    local dstPath = resPath .. 'ActiveTheme.inc'
    local sf = io.open(srcPath, 'rb')
    if not sf then return end
    local data = sf:read('*all')
    sf:close()
    local df = io.open(dstPath, 'wb')
    if not df then return end
    df:write(data)
    df:close()
    SKIN:Bang('!RefreshGroup', 'PinkPrincess')
end

function NextTheme()
    local idx = findCurrentIndex() + 1
    if idx > #themes then idx = 1 end
    applyIndex(idx)
end

function PrevTheme()
    local idx = findCurrentIndex() - 1
    if idx < 1 then idx = #themes end
    applyIndex(idx)
end
'@

Write-RainmeterFile "@Resources\ThemeSwitcher.lua" $themeSwitcherLua

$mediaReaderLua = @'
-- Reads real Windows 11 SMTC metadata written by PinkMode.exe (never invents fake songs!)
local mediaFile = ''
local coverFile = ''

function Initialize()
    mediaFile = SKIN:GetVariable('@') .. 'media.txt'
    coverFile = SKIN:GetVariable('@') .. 'cover.png'
end

function Update()
    local data = {
        active = '0',
        playing = '0',
        title = 'No song playing',
        artist = 'Play Spotify or media to start',
        source = 'Media',
        pos = '0:00',
        dur = '0:00',
        pct = '0',
        cover = '0'
    }

    local f = io.open(mediaFile, 'r')
    if f then
        for line in f:lines() do
            line = line:gsub('\r', ''):gsub('^\239\187\191', '')
            local k, v = line:match('^([^=]+)=(.*)$')
            if k and v then
                data[k] = v
            end
        end
        f:close()
    end

    SKIN:Bang('!SetOption', 'MeterSongTitle', 'Text', data.title)
    SKIN:Bang('!SetOption', 'MeterSongArtist', 'Text', data.artist)
    SKIN:Bang('!SetOption', 'MeterSourceBadge', 'Text', data.active == '1' and data.source or 'Offline')
    SKIN:Bang('!SetOption', 'MeterTimePos', 'Text', data.pos)
    SKIN:Bang('!SetOption', 'MeterTimeDur', 'Text', data.dur)
    SKIN:Bang('!SetOption', 'MeterPlayBtn', 'Text', data.playing == '1' and '❚❚' or '▶')
    local pct = tonumber(data.pct) or 0
    local barW = math.floor(248 * math.max(0, math.min(100, pct)) / 100)
    local accentColor = SKIN:GetVariable('Accent') or '255,95,172,255'
    SKIN:Bang('!SetOption', 'MeterProgressFill', 'Shape', 'Rectangle 20,128,' .. tostring(barW) .. ',5,2.5 | Fill Color ' .. accentColor .. ' | StrokeWidth 0')

    if data.cover == '1' then
        local cf = io.open(coverFile, 'rb')
        if cf then
            cf:close()
            SKIN:Bang('!SetOption', 'MeterCoverImage', 'ImageName', coverFile)
            SKIN:Bang('!ShowMeter', 'MeterCoverImage')
            SKIN:Bang('!HideMeter', 'MeterCoverFallback')
        else
            SKIN:Bang('!HideMeter', 'MeterCoverImage')
            SKIN:Bang('!ShowMeter', 'MeterCoverFallback')
        end
    else
        SKIN:Bang('!HideMeter', 'MeterCoverImage')
        SKIN:Bang('!ShowMeter', 'MeterCoverFallback')
    end

    return pct
end
'@

Write-RainmeterFile "@Resources\MediaReader.lua" $mediaReaderLua

$defaultTasks = @'
0|Study DSA / C++
0|Stay healthy & hydrated
0|Achieve my dream goals ♡
0|Be the best version of me
'@

Write-RainmeterFile "@Resources\tasks.txt" $defaultTasks $true

$todoLua = @'
-- PinkPrincess persistent interactive To-Do list (zero background processes, plain UTF-8 file)
local tasks = {}
local maxVisible = 6

function Initialize()
    tasksFile = SKIN:GetVariable('TasksFile')
    LoadTasks()
    Render()
end

function LoadTasks()
    tasks = {}
    local f = io.open(tasksFile, 'r')
    if not f then
        return
    end
    for line in f:lines() do
        line = line:gsub('\r', ''):gsub('^\239\187\191', '')
        if line ~= '' then
            local done, text = line:match('^([01])|(.*)$')
            if done and text and text ~= '' then
                table.insert(tasks, { done = (done == '1'), text = text })
            end
        end
    end
    f:close()
end

function SaveTasks()
    local tmp = tasksFile .. '.tmp'
    local f = io.open(tmp, 'w')
    if not f then
        -- Fallback direct write
        f = io.open(tasksFile, 'w')
        if not f then return end
        for _, t in ipairs(tasks) do
            f:write((t.done and '1' or '0') .. '|' .. t.text .. '\n')
        end
        f:close()
        return
    end
    for _, t in ipairs(tasks) do
        f:write((t.done and '1' or '0') .. '|' .. t.text .. '\n')
    end
    f:close()
    os.remove(tasksFile)
    os.rename(tmp, tasksFile)
end

function ToggleTask(idx)
    if tasks[idx] then
        tasks[idx].done = not tasks[idx].done
        SaveTasks()
        Render()
    end
end

function DeleteTask(idx)
    if tasks[idx] then
        table.remove(tasks, idx)
        SaveTasks()
        Render()
    end
end

function AddTask(text)
    if not text then return end
    text = text:gsub('\r', ''):gsub('\n', ''):gsub('|', '/'):match('^%s*(.-)%s*$')
    if text == '' then return end
    table.insert(tasks, { done = false, text = text })
    SaveTasks()
    Render()
end

function ClearCompleted()
    local kept = {}
    for _, t in ipairs(tasks) do
        if not t.done then
            table.insert(kept, t)
        end
    end
    tasks = kept
    SaveTasks()
    Render()
end

function ReloadFromDisk()
    LoadTasks()
    Render()
end

function Render()
    local accentHex = SKIN:GetVariable('Accent')
    local textMain = SKIN:GetVariable('TextMain')
    local textMuted = SKIN:GetVariable('TextMuted')

    for i = 1, maxVisible do
        local item = tasks[i]
        if item then
            local glyph = item.done and '♥' or '□'
            local color = item.done and textMuted or textMain
            local boxColor = item.done and accentHex or textMuted
            SKIN:Bang('!SetOption', 'MeterTaskCheck' .. i, 'Text', glyph)
            SKIN:Bang('!SetOption', 'MeterTaskCheck' .. i, 'FontColor', boxColor)
            SKIN:Bang('!SetOption', 'MeterTaskText' .. i, 'Text', item.text)
            SKIN:Bang('!SetOption', 'MeterTaskText' .. i, 'FontColor', color)
            SKIN:Bang('!ShowMeter', 'MeterTaskCheck' .. i)
            SKIN:Bang('!ShowMeter', 'MeterTaskText' .. i)
            SKIN:Bang('!ShowMeter', 'MeterTaskDel' .. i)
        else
            SKIN:Bang('!HideMeter', 'MeterTaskCheck' .. i)
            SKIN:Bang('!HideMeter', 'MeterTaskText' .. i)
            SKIN:Bang('!HideMeter', 'MeterTaskDel' .. i)
        end
    end

    local remaining = 0
    for _, t in ipairs(tasks) do
        if not t.done then remaining = remaining + 1 end
    end
    if #tasks == 0 then
        SKIN:Bang('!SetOption', 'MeterTaskEmpty', 'Text', 'All clear! Click + Add ♡')
        SKIN:Bang('!ShowMeter', 'MeterTaskEmpty')
    else
        SKIN:Bang('!HideMeter', 'MeterTaskEmpty')
    end
    SKIN:Bang('!SetOption', 'MeterTaskCount', 'Text', remaining .. ' left')
    SKIN:Bang('!UpdateMeter', '*')
    SKIN:Bang('!Redraw')
end
'@

Write-RainmeterFile "@Resources\Todo.lua" $todoLua

# ==========================================================
# 3. WIDGET 1 — REFINED CLOCK (Smaller, Elegant, Subtle Pink Glow)
# ==========================================================

$clockIni = @'
[Rainmeter]
Update=1000
AccurateText=1
DynamicWindowSize=1
BackgroundMode=2
SolidColor=0,0,0,1
Group=PinkPrincess
@Include=#@#ActiveTheme.inc
MouseOverAction=[!SetOption MeterGreeting FontColor "#AccentSoft#"][!SetOption MeterTimeGlow FontEffectColor "255,110,185,155"][!UpdateMeter MeterGreeting][!UpdateMeter MeterTimeGlow][!Redraw]
MouseLeaveAction=[!SetOption MeterGreeting FontColor "#Accent#"][!SetOption MeterTimeGlow FontEffectColor "255,95,172,95"][!UpdateMeter MeterGreeting][!UpdateMeter MeterTimeGlow][!Redraw]

[Variables]
FontDisplay=Georgia
FontScript=Segoe Script
W=380
AutoPlace=1

[MeasureAutoPlace]
Measure=Calc
Formula=#AutoPlace#
IfCondition=MeasureAutoPlace = 1
IfTrueAction=[!Move (#WORKAREAWIDTH#/2-300) 36][!WriteKeyValue Variables AutoPlace 0]
DynamicVariables=1

[MeasureTime]
Measure=Time
Format=%I:%M

[MeasureAMPM]
Measure=Time
Format=%p

[MeasureDate]
Measure=Time
Format=%A  •  %B %d, %Y

[MeasureHour]
Measure=Time
Format=%H
Substitute="":"0"

[MeasureGreeting]
Measure=Calc
Formula=MeasureHour
IfCondition=MeasureHour < 12
IfTrueAction=[!SetOption MeterGreeting Text "Good morning, princess ♡"]
IfCondition2=(MeasureHour >= 12) && (MeasureHour < 17)
IfTrueAction2=[!SetOption MeterGreeting Text "Good afternoon, cutie ♡"]
IfCondition3=(MeasureHour >= 17) && (MeasureHour < 21)
IfTrueAction3=[!SetOption MeterGreeting Text "Good evening, darling ♡"]
IfCondition4=MeasureHour >= 21
IfTrueAction4=[!SetOption MeterGreeting Text "Sweet dreams, cutie ♡"]
DynamicVariables=1

[MeasurePulse]
Measure=Calc
Formula=Round(165 + 80 * Sin(Counter * 0.55))

; Subtle soft pink halo behind digits
[MeterTimeGlow]
Meter=String
MeasureName=MeasureTime
FontFace=#FontDisplay#
FontSize=50
FontColor=255,140,200,48
AntiAlias=1
StringAlign=Center
StringEffect=Shadow
FontEffectColor=255,95,172,95
X=(#W#/2 - 18)
Y=1
DynamicVariables=1

[MeterTime]
Meter=String
MeasureName=MeasureTime
FontFace=#FontDisplay#
FontSize=50
FontColor=#TextMain#
AntiAlias=1
StringAlign=Center
StringEffect=Shadow
FontEffectColor=255,95,172,115
X=(#W#/2 - 18)
Y=0
DynamicVariables=1

[MeterAMPM]
Meter=String
MeasureName=MeasureAMPM
FontFace=#FontDisplay#
FontSize=16.5
FontColor=#AccentSoft#
AntiAlias=1
X=(#W#/2 + 78)
Y=27
DynamicVariables=1

[MeterHeart]
Meter=String
Text=♡
FontFace=Segoe UI Symbol
FontSize=23
FontColor=#SparkleColor#,[MeasurePulse]
AntiAlias=1
X=(#W#/2 + 114)
Y=18
DynamicVariables=1

[MeterRibbonLine]
Meter=Shape
Shape=Line 58,76,(#W#-58),76 | StrokeWidth 1 | Stroke Color #AccentSoft#
Shape2=Ellipse 54,76,3,3 | Fill Color #TextMain# | StrokeWidth 0
Shape3=Ellipse (#W#-54),76,3,3 | Fill Color #TextMain# | StrokeWidth 0
Shape4=Path Diamond | Fill Color #Accent# | StrokeWidth 0
Diamond=(#W#/2),70.5 | LineTo (#W#/2+5.5),76 | LineTo (#W#/2),81.5 | LineTo (#W#/2-5.5),76 | ClosePath 1
AntiAlias=1

[MeterDate]
Meter=String
MeasureName=MeasureDate
FontFace=#FontDisplay#
FontSize=13.5
FontColor=#TextSub#
AntiAlias=1
StringAlign=Center
X=(#W#/2)
Y=88
DynamicVariables=1

[MeterGreeting]
Meter=String
Text=Sweet dreams, cutie ♡
FontFace=#FontScript#
FontSize=17.5
FontColor=#Accent#
AntiAlias=1
StringAlign=Center
StringEffect=Shadow
FontEffectColor=255,130,195,80
X=(#W#/2)
Y=112
DynamicVariables=1
'@

Write-RainmeterFile "Clock\Clock.ini" $clockIni

# ==========================================================
# 4. WIDGET 2 — SYSTEM MONITOR (Zero Fake 0.0°C GPU Readings!)
# ==========================================================

$systemIni = @'
[Rainmeter]
Update=1000
AccurateText=1
DynamicWindowSize=1
BackgroundMode=2
SolidColor=0,0,0,1
Group=PinkPrincess
@Include=#@#ActiveTheme.inc
MouseOverAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.6 | Stroke Color #PanelBorderHover#"][!UpdateMeter MeterGlow][!Redraw]
MouseLeaveAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#"][!UpdateMeter MeterGlow][!Redraw]

[Variables]
PanelW=288
PanelH=272
FontUI=Segoe UI
FontDisplay=Georgia
AutoPlace=1

[MeasureAutoPlace]
Measure=Calc
Formula=#AutoPlace#
IfCondition=MeasureAutoPlace = 1
IfTrueAction=[!Move (#WORKAREAWIDTH#-604) 28][!WriteKeyValue Variables AutoPlace 0]
DynamicVariables=1

; ── CPU (Ryzen 5 5600H) ────────────────────────────────────
[MeasureCPU]
Measure=CPU
Processor=0
AverageSize=2

; ── RAM (Exact Used GB, Total GB & Percent) ───────────────
[MeasureRAMUsedBytes]
Measure=PhysicalMemory
InvertMeasure=0

[MeasureRAMTotalBytes]
Measure=PhysicalMemory
Total=1

[MeasureRAMUsedGB]
Measure=Calc
Formula=MeasureRAMUsedBytes / 1073741824

[MeasureRAMTotalGB]
Measure=Calc
Formula=MeasureRAMTotalBytes / 1073741824

[MeasureRAMPercent]
Measure=Calc
Formula=(MeasureRAMUsedBytes / MeasureRAMTotalBytes) * 100
MinValue=0
MaxValue=100

; ── Disk C: (Exact Used/Total GB + Percent) ───────────────
[MeasureDiskFreeBytes]
Measure=FreeDiskSpace
Drive=C:
InvertMeasure=0
UpdateDivider=5

[MeasureDiskTotalBytes]
Measure=FreeDiskSpace
Drive=C:
Total=1
UpdateDivider=30

[MeasureDiskUsedGB]
Measure=Calc
Formula=(MeasureDiskTotalBytes - MeasureDiskFreeBytes) / 1073741824
UpdateDivider=5

[MeasureDiskTotalGB]
Measure=Calc
Formula=MeasureDiskTotalBytes / 1073741824
UpdateDivider=30

[MeasureDiskUsedPercent]
Measure=Calc
Formula=(1 - (MeasureDiskFreeBytes / MeasureDiskTotalBytes)) * 100
MinValue=0
MaxValue=100
UpdateDivider=5

; ── NVIDIA RTX 3050 — HWiNFO64 VSB SENSOR AVAILABILITY CHECK ─
; Checks Label0 (never guesses!) — if missing, hides numeric 0.0°C meters and shows "--" placeholders.
[MeasureHWiNFOAvailable]
Measure=Registry
RegHKey=HKEY_CURRENT_USER
RegKey=SOFTWARE\HWiNFO64\VSB
RegValue=Label0
UpdateDivider=3
IfMatch=^$
IfMatchAction=[!HideMeter MeterGPUVal][!HideMeter MeterGPUBar][!HideMeter MeterGPUTempVal][!HideMeter MeterGPUVramVal][!ShowMeter MeterGPUValNA][!ShowMeter MeterGPUTempNA][!ShowMeter MeterGPUVramNA][!ShowMeter MeterGPUHint]
IfNotMatchAction=[!ShowMeter MeterGPUVal][!ShowMeter MeterGPUBar][!ShowMeter MeterGPUTempVal][!ShowMeter MeterGPUVramVal][!HideMeter MeterGPUValNA][!HideMeter MeterGPUTempNA][!HideMeter MeterGPUVramNA][!HideMeter MeterGPUHint]

[MeasureGPUTemp]
Measure=Registry
RegHKey=HKEY_CURRENT_USER
RegKey=SOFTWARE\HWiNFO64\VSB
RegValue=ValueRaw0
UpdateDivider=2
IfCondition=MeasureGPUTemp > 75
IfTrueAction=[!SetOption MeterGPUTempVal FontColor "#AlertWarm#"]
IfFalseAction=[!SetOption MeterGPUTempVal FontColor "#AccentSoft#"]

[MeasureGPULoad]
Measure=Registry
RegHKey=HKEY_CURRENT_USER
RegKey=SOFTWARE\HWiNFO64\VSB
RegValue=ValueRaw1
UpdateDivider=2
MinValue=0
MaxValue=100

[MeasureGPUMemory]
Measure=Registry
RegHKey=HKEY_CURRENT_USER
RegKey=SOFTWARE\HWiNFO64\VSB
RegValue=ValueRaw2
UpdateDivider=2
MinValue=0
MaxValue=100

; ── Unified Glossy Glass Panel ─────────────────────────────
[MeterGlow]
Meter=Shape
Shape=Rectangle 2,2,(#PanelW#-4),(#PanelH#-4),20 | Fill Color 0,0,0,0 | StrokeWidth 3.5 | Stroke Color #PanelGlow#
Shape2=Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#
Shape3=Rectangle 12,8,(#PanelW#-24),24,11 | Fill LinearGradient GlossGrad | StrokeWidth 0
PanelGrad=135 | #PanelFillTop# ; 0.0 | #PanelFillBottom# ; 1.0
GlossGrad=90 | #PanelGloss# ; 0.0 | 255,255,255,0 ; 1.0
AntiAlias=1

[MeterPearlAccent]
Meter=Shape
Shape=Ellipse (#PanelW#-43),24,2.4,2.4 | Fill Color #TextMain# | StrokeWidth 0
Shape2=Ellipse (#PanelW#-52),24,1.7,1.7 | Fill Color #AccentSoft# | StrokeWidth 0
AntiAlias=1

[MeterTitle]
Meter=String
Text=System
FontFace=#FontDisplay#
FontSize=15
FontWeight=700
FontColor=#TextMain#
X=20
Y=14
AntiAlias=1

[MeterHeart]
Meter=String
Text=♡
FontFace=Segoe UI Symbol
FontSize=18
FontColor=#Accent#
X=(#PanelW#-20)
Y=11
StringAlign=Right
AntiAlias=1

[MeterDivider]
Meter=Shape
Shape=Line 20,44,(#PanelW#-20),44 | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

; ── CPU ────────────────────────────────────────────────────
[MeterCPULabel]
Meter=String
Text=✦  CPU  ·  Ryzen 5
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextSub#
X=20
Y=55
AntiAlias=1

[MeterCPUVal]
Meter=String
MeasureName=MeasureCPU
Text=%1%
NumOfDecimals=0
FontFace=#FontUI#
FontSize=11
FontWeight=700
FontColor=#TextMain#
X=(#PanelW#-20)
Y=54
StringAlign=Right
AntiAlias=1

[MeterCPUBar]
Meter=Bar
MeasureName=MeasureCPU
X=20
Y=76
W=(#PanelW#-40)
H=6
BarColor=#Accent#
SolidColor=#BarTrack#
BarOrientation=Horizontal

; ── RAM ────────────────────────────────────────────────────
[MeterRAMLabel]
Meter=String
MeasureName=MeasureRAMUsedGB
MeasureName2=MeasureRAMTotalGB
Text=✦  RAM  (%1 / %2 GB)
NumOfDecimals=1
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextSub#
X=20
Y=93
AntiAlias=1

[MeterRAMVal]
Meter=String
MeasureName=MeasureRAMPercent
Text=%1%
NumOfDecimals=0
FontFace=#FontUI#
FontSize=11
FontWeight=700
FontColor=#TextMain#
X=(#PanelW#-20)
Y=92
StringAlign=Right
AntiAlias=1

[MeterRAMBar]
Meter=Bar
MeasureName=MeasureRAMPercent
X=20
Y=114
W=(#PanelW#-40)
H=6
BarColor=#AccentSoft#
SolidColor=#BarTrack#
BarOrientation=Horizontal

; ── GPU (RTX 3050 · HWiNFO64 Honest Availability) ──────────
[MeterGPULabel]
Meter=String
Text=✦  GPU  ·  RTX 3050
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextSub#
X=20
Y=131
AntiAlias=1

[MeterGPUVal]
Meter=String
MeasureName=MeasureGPULoad
Text=%1%
NumOfDecimals=0
FontFace=#FontUI#
FontSize=11
FontWeight=700
FontColor=#TextMain#
X=(#PanelW#-20)
Y=130
StringAlign=Right
Hidden=1
AntiAlias=1

[MeterGPUValNA]
Meter=String
Text=--
FontFace=#FontUI#
FontSize=11
FontWeight=700
FontColor=#TextMuted#
X=(#PanelW#-20)
Y=130
StringAlign=Right
AntiAlias=1

[MeterGPUBarTrack]
Meter=Shape
Shape=Rectangle 20,152,(#PanelW#-40),6,3 | Fill Color #BarTrack# | StrokeWidth 0
AntiAlias=1

[MeterGPUBar]
Meter=Bar
MeasureName=MeasureGPULoad
X=20
Y=152
W=(#PanelW#-40)
H=6
BarColor=#Accent#
SolidColor=0,0,0,0
BarOrientation=Horizontal
Hidden=1

[MeterGPUDetailBox]
Meter=Shape
Shape=Rectangle 20,167,(#PanelW#-40),34,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterGPUTempLbl]
Meter=String
Text=Temp
FontFace=#FontUI#
FontSize=9.5
FontColor=#TextMuted#
X=30
Y=176
AntiAlias=1

[MeterGPUTempVal]
Meter=String
MeasureName=MeasureGPUTemp
Text=%1 °C
NumOfDecimals=1
FontFace=#FontUI#
FontSize=10
FontWeight=700
FontColor=#AccentSoft#
X=122
Y=176
StringAlign=Right
Hidden=1
AntiAlias=1

[MeterGPUTempNA]
Meter=String
Text=-- °C
FontFace=#FontUI#
FontSize=10
FontWeight=700
FontColor=#TextMuted#
X=122
Y=176
StringAlign=Right
AntiAlias=1

[MeterGPUVramLbl]
Meter=String
Text=VRAM
FontFace=#FontUI#
FontSize=9.5
FontColor=#TextMuted#
X=154
Y=176
AntiAlias=1

[MeterGPUVramVal]
Meter=String
MeasureName=MeasureGPUMemory
Text=%1%
NumOfDecimals=1
FontFace=#FontUI#
FontSize=10
FontWeight=700
FontColor=#AccentSoft#
X=(#PanelW#-30)
Y=176
StringAlign=Right
Hidden=1
AntiAlias=1

[MeterGPUVramNA]
Meter=String
Text=-- %
FontFace=#FontUI#
FontSize=10
FontWeight=700
FontColor=#TextMuted#
X=(#PanelW#-30)
Y=176
StringAlign=Right
AntiAlias=1

[MeterGPUHint]
Meter=String
Text=Start HWiNFO64 · Enable Gadget reporting
FontFace=#FontUI#
FontSize=8.5
FontColor=#TextMuted#
X=(#PanelW#/2)
Y=205
StringAlign=Center
AntiAlias=1

; ── Disk C: ────────────────────────────────────────────────
[MeterDiskLabel]
Meter=String
MeasureName=MeasureDiskUsedGB
MeasureName2=MeasureDiskTotalGB
Text=✦  Disk C: (%1 / %2 GB)
NumOfDecimals=0
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextSub#
X=20
Y=222
AntiAlias=1

[MeterDiskVal]
Meter=String
MeasureName=MeasureDiskUsedPercent
Text=%1%
NumOfDecimals=0
FontFace=#FontUI#
FontSize=11
FontWeight=700
FontColor=#TextMain#
X=(#PanelW#-20)
Y=221
StringAlign=Right
AntiAlias=1

[MeterDiskBar]
Meter=Bar
MeasureName=MeasureDiskUsedPercent
X=20
Y=243
W=(#PanelW#-40)
H=6
BarColor=#AccentAlt#
SolidColor=#BarTrack#
BarOrientation=Horizontal
'@

Write-RainmeterFile "System\System.ini" $systemIni

# ==========================================================
# 5. WIDGET 3 — NETWORK MONITOR (Unified Glass + Hover Glow)
# ==========================================================

$networkIni = @'
[Rainmeter]
Update=1000
AccurateText=1
DynamicWindowSize=1
BackgroundMode=2
SolidColor=0,0,0,1
Group=PinkPrincess
@Include=#@#ActiveTheme.inc
MouseOverAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.6 | Stroke Color #PanelBorderHover#"][!UpdateMeter MeterGlow][!Redraw]
MouseLeaveAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#"][!UpdateMeter MeterGlow][!Redraw]

[Variables]
PanelW=288
PanelH=218
FontUI=Segoe UI
FontDisplay=Georgia
AutoPlace=1

[MeasureAutoPlace]
Measure=Calc
Formula=#AutoPlace#
IfCondition=MeasureAutoPlace = 1
IfTrueAction=[!Move (#WORKAREAWIDTH#-304) 28][!WriteKeyValue Variables AutoPlace 0]
DynamicVariables=1

; Auto-selects best active adapter — NEVER queries or exposes public IP address.
[MeasureNetIn]
Measure=NetIn
Interface=Best
AverageSize=3

[MeasureNetOut]
Measure=NetOut
Interface=Best
AverageSize=3

[MeasureDownloadMbps]
Measure=Calc
Formula=MeasureNetIn * 8 / 1000000
MinValue=0

[MeasureUploadMbps]
Measure=Calc
Formula=MeasureNetOut * 8 / 1000000
MinValue=0

[MeasureNetTotalBytes]
Measure=NetTotal
Interface=Best
UpdateDivider=5

[MeasureNetTotalGB]
Measure=Calc
Formula=MeasureNetTotalBytes / 1073741824
UpdateDivider=5

[MeterGlow]
Meter=Shape
Shape=Rectangle 2,2,(#PanelW#-4),(#PanelH#-4),20 | Fill Color 0,0,0,0 | StrokeWidth 3.5 | Stroke Color #PanelGlow#
Shape2=Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#
Shape3=Rectangle 12,8,(#PanelW#-24),24,11 | Fill LinearGradient GlossGrad | StrokeWidth 0
PanelGrad=135 | #PanelFillTop# ; 0.0 | #PanelFillBottom# ; 1.0
GlossGrad=90 | #PanelGloss# ; 0.0 | 255,255,255,0 ; 1.0
AntiAlias=1

[MeterTitle]
Meter=String
Text=Network
FontFace=#FontDisplay#
FontSize=15
FontWeight=700
FontColor=#TextMain#
X=20
Y=14
AntiAlias=1

[MeterHeart]
Meter=String
Text=♡
FontFace=Segoe UI Symbol
FontSize=18
FontColor=#Accent#
X=(#PanelW#-20)
Y=11
StringAlign=Right
AntiAlias=1

[MeterDivider]
Meter=Shape
Shape=Line 20,44,(#PanelW#-20),44 | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterDownBox]
Meter=Shape
Shape=Rectangle 20,55,119,44,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterDownLbl]
Meter=String
Text=↓ Download
FontFace=#FontUI#
FontSize=9
FontColor=#TextMuted#
X=30
Y=61
AntiAlias=1

[MeterDownVal]
Meter=String
MeasureName=MeasureDownloadMbps
Text=%1 Mbps
NumOfDecimals=2
FontFace=#FontUI#
FontSize=11.5
FontWeight=700
FontColor=#Accent#
X=30
Y=76
AntiAlias=1

[MeterUpBox]
Meter=Shape
Shape=Rectangle 149,55,119,44,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterUpLbl]
Meter=String
Text=↑ Upload
FontFace=#FontUI#
FontSize=9
FontColor=#TextMuted#
X=159
Y=61
AntiAlias=1

[MeterUpVal]
Meter=String
MeasureName=MeasureUploadMbps
Text=%1 Mbps
NumOfDecimals=2
FontFace=#FontUI#
FontSize=11.5
FontWeight=700
FontColor=#AccentSoft#
X=159
Y=76
AntiAlias=1

[MeterGraphFrame]
Meter=Shape
Shape=Rectangle 20,111,(#PanelW#-40),76,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterHistogram]
Meter=Histogram
MeasureName=MeasureDownloadMbps
MeasureName2=MeasureUploadMbps
X=27
Y=119
W=(#PanelW#-54)
H=60
PrimaryColor=#Accent#
SecondaryColor=#AccentAlt#
BothColor=#AccentSoft#
GraphStart=Right
GraphOrientation=Horizontal
AutoScale=1
AntiAlias=1

[MeterFooter]
Meter=String
MeasureName=MeasureNetTotalGB
Text=Session: %1 GB  ·  Auto Adapter
NumOfDecimals=2
FontFace=#FontUI#
FontSize=9
FontColor=#TextMuted#
X=(#PanelW#/2)
Y=195
StringAlign=Center
AntiAlias=1
'@

Write-RainmeterFile "Network\Network.ini" $networkIni

# ==========================================================
# 6. WIDGET 4 — REAL SPOTIFY & WINDOWS 11 SMTC MUSIC PLAYER
# ==========================================================

$musicIni = @"
[Rainmeter]
Update=1000
AccurateText=1
DynamicWindowSize=1
BackgroundMode=2
SolidColor=0,0,0,1
Group=PinkPrincess
@Include=#@#ActiveTheme.inc
MouseOverAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.6 | Stroke Color #PanelBorderHover#"][!UpdateMeter MeterGlow][!Redraw]
MouseLeaveAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#"][!UpdateMeter MeterGlow][!Redraw]

[Variables]
PanelW=288
PanelH=200
FontUI=Segoe UI
FontDisplay=Georgia
BridgeExe=$PinkModeExePath
AutoPlace=1

[MeasureAutoPlace]
Measure=Calc
Formula=#AutoPlace#
IfCondition=MeasureAutoPlace = 1
IfTrueAction=[!Move (#WORKAREAWIDTH#-304) 262][!WriteKeyValue Variables AutoPlace 0]
DynamicVariables=1

[MeasureMediaReader]
Measure=Script
ScriptFile=#@#MediaReader.lua

[MeterGlow]
Meter=Shape
Shape=Rectangle 2,2,(#PanelW#-4),(#PanelH#-4),20 | Fill Color 0,0,0,0 | StrokeWidth 3.5 | Stroke Color #PanelGlow#
Shape2=Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#
Shape3=Rectangle 12,8,(#PanelW#-24),24,11 | Fill LinearGradient GlossGrad | StrokeWidth 0
PanelGrad=135 | #PanelFillTop# ; 0.0 | #PanelFillBottom# ; 1.0
GlossGrad=90 | #PanelGloss# ; 0.0 | 255,255,255,0 ; 1.0
AntiAlias=1

[MeterTitleHeader]
Meter=String
Text=Now Playing
FontFace=#FontDisplay#
FontSize=15
FontWeight=700
FontColor=#TextMain#
X=20
Y=14
AntiAlias=1

[MeterSourceBadge]
Meter=String
Text=Offline
FontFace=#FontUI#
FontSize=8.5
FontWeight=600
FontColor=#AccentSoft#
X=(#PanelW#-20)
Y=18
StringAlign=Right
AntiAlias=1

[MeterDivider]
Meter=Shape
Shape=Line 20,44,(#PanelW#-20),44 | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterCoverFrame]
Meter=Shape
Shape=Rectangle 20,52,64,64,10 | Fill Color #PanelInnerFill# | StrokeWidth 1.2 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterCoverFallback]
Meter=String
Text=♫
FontFace=Segoe UI Symbol
FontSize=26
FontColor=#Accent#
X=52
Y=65
StringAlign=Center
AntiAlias=1

[MeterCoverImage]
Meter=Image
X=22
Y=54
W=60
H=60
PreserveAspectRatio=2
AntiAlias=1
Hidden=1
DynamicVariables=1

[MeterSongTitle]
Meter=String
Text=No song playing
FontFace=#FontUI#
FontSize=11.5
FontWeight=700
FontColor=#TextMain#
X=98
Y=62
W=170
H=22
ClipString=1
AntiAlias=1

[MeterSongArtist]
Meter=String
Text=Play Spotify or media to start
FontFace=#FontUI#
FontSize=9.8
FontColor=#TextSub#
X=98
Y=84
W=170
H=20
ClipString=1
AntiAlias=1

[MeterProgressTrack]
Meter=Shape
Shape=Rectangle 20,128,248,5,2.5 | Fill Color #BarTrack# | StrokeWidth 0
AntiAlias=1

[MeterProgressFill]
Meter=Shape
Shape=Rectangle 20,128,0,5,2.5 | Fill Color #Accent# | StrokeWidth 0
X=0
Y=0
W=0
H=5
AntiAlias=1
DynamicVariables=1

[MeterTimePos]
Meter=String
Text=0:00
FontFace=#FontUI#
FontSize=8.5
FontColor=#TextMuted#
X=20
Y=136
AntiAlias=1

[MeterTimeDur]
Meter=String
Text=0:00
FontFace=#FontUI#
FontSize=8.5
FontColor=#TextMuted#
X=(#PanelW#-20)
Y=136
StringAlign=Right
AntiAlias=1

; Real Windows 11 SMTC + VK_MEDIA_* playback controls (via headless PinkMode CLI)
[MeterPrevBtn]
Meter=String
Text=⏮
FontFace=Segoe UI Symbol
FontSize=17
FontColor=#AccentSoft#
X=(#PanelW#/2 - 54)
Y=153
StringAlign=Center
AntiAlias=1
MouseOverAction=[!SetOption MeterPrevBtn FontColor "#TextMain#"][!Redraw]
MouseLeaveAction=[!SetOption MeterPrevBtn FontColor "#AccentSoft#"][!Redraw]
LeftMouseUpAction=["#BridgeExe#" --media-prev]

[MeterPlayCircle]
Meter=Shape
Shape=Ellipse (#PanelW#/2),166,19,19 | Fill Color #Accent# | StrokeWidth 1.4 | Stroke Color #TextMain#
AntiAlias=1
MouseOverAction=[!SetOption MeterPlayCircle Shape "Ellipse (#PanelW#/2),166,20.5,20.5 | Fill Color #AccentSoft# | StrokeWidth 1.5 | Stroke Color #TextMain#"][!Redraw]
MouseLeaveAction=[!SetOption MeterPlayCircle Shape "Ellipse (#PanelW#/2),166,19,19 | Fill Color #Accent# | StrokeWidth 1.4 | Stroke Color #TextMain#"][!Redraw]
LeftMouseUpAction=["#BridgeExe#" --media-playpause]

[MeterPlayBtn]
Meter=String
Text=▶
FontFace=Segoe UI Symbol
FontSize=14
FontColor=255,255,255,255
X=(#PanelW#/2 + 1)
Y=156
StringAlign=Center
AntiAlias=1
LeftMouseUpAction=["#BridgeExe#" --media-playpause]

[MeterNextBtn]
Meter=String
Text=⏭
FontFace=Segoe UI Symbol
FontSize=17
FontColor=#AccentSoft#
X=(#PanelW#/2 + 54)
Y=153
StringAlign=Center
AntiAlias=1
MouseOverAction=[!SetOption MeterNextBtn FontColor "#TextMain#"][!Redraw]
MouseLeaveAction=[!SetOption MeterNextBtn FontColor "#AccentSoft#"][!Redraw]
LeftMouseUpAction=["#BridgeExe#" --media-next]
"@

Write-RainmeterFile "Music\Music.ini" $musicIni

# ==========================================================
# 7. WIDGET 5 — INTERACTIVE PERSISTENT TO-DO LIST (with × delete!)
# ==========================================================

$todoIni = @'
[Rainmeter]
Update=2000
AccurateText=1
DynamicWindowSize=1
BackgroundMode=2
SolidColor=0,0,0,1
Group=PinkPrincess
@Include=#@#ActiveTheme.inc
MouseOverAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.6 | Stroke Color #PanelBorderHover#"][!UpdateMeter MeterGlow][!Redraw]
MouseLeaveAction=[!SetOption MeterGlow Shape2 "Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#"][!UpdateMeter MeterGlow][!Redraw]

[Variables]
PanelW=288
PanelH=228
FontUI=Segoe UI
FontDisplay=Georgia
TasksFile=#@#tasks.txt
AutoPlace=1

[MeasureAutoPlace]
Measure=Calc
Formula=#AutoPlace#
IfCondition=MeasureAutoPlace = 1
IfTrueAction=[!Move (#WORKAREAWIDTH#-304) 478][!WriteKeyValue Variables AutoPlace 0]
DynamicVariables=1

[MeasureTodoScript]
Measure=Script
ScriptFile=#@#Todo.lua

[MeasureInputTask]
Measure=Plugin
Plugin=InputText
SolidColor=36,10,24,245
FontColor=255,234,245,255
FontFace=Segoe UI
FontSize=10
X=20
Y=188
W=248
H=24
FocusDismiss=1
DefaultValue=
Command1=[!CommandMeasure MeasureTodoScript "AddTask('$UserInput$')"]

[MeterGlow]
Meter=Shape
Shape=Rectangle 2,2,(#PanelW#-4),(#PanelH#-4),20 | Fill Color 0,0,0,0 | StrokeWidth 3.5 | Stroke Color #PanelGlow#
Shape2=Rectangle 3,3,(#PanelW#-6),(#PanelH#-6),18 | Fill LinearGradient PanelGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#
Shape3=Rectangle 12,8,(#PanelW#-24),24,11 | Fill LinearGradient GlossGrad | StrokeWidth 0
PanelGrad=135 | #PanelFillTop# ; 0.0 | #PanelFillBottom# ; 1.0
GlossGrad=90 | #PanelGloss# ; 0.0 | 255,255,255,0 ; 1.0
AntiAlias=1

[MeterTitle]
Meter=String
Text=To-do List ♡
FontFace=#FontDisplay#
FontSize=15
FontWeight=700
FontColor=#TextMain#
X=20
Y=14
AntiAlias=1

[MeterTaskCount]
Meter=String
Text=0 left
FontFace=#FontUI#
FontSize=9.5
FontColor=#AccentSoft#
X=(#PanelW#-20)
Y=18
StringAlign=Right
AntiAlias=1

[MeterDivider]
Meter=Shape
Shape=Line 20,44,(#PanelW#-20),44 | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1

[MeterTaskEmpty]
Meter=String
Text=All clear! Click + Add ♡
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMuted#
X=(#PanelW#/2)
Y=102
StringAlign=Center
Hidden=1
AntiAlias=1

; 6 interactive persistent task rows with individual delete (×) button
[MeterTaskCheck1]
Meter=String
Text=□
FontFace=Segoe UI Symbol
FontSize=12.5
FontColor=#Accent#
X=20
Y=52
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(1)"]

[MeterTaskText1]
Meter=String
Text=
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMain#
X=44
Y=53
W=204
H=20
ClipString=1
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(1)"]

[MeterTaskDel1]
Meter=String
Text=×
FontFace=Segoe UI
FontSize=11
FontColor=#TextMuted#
X=(#PanelW#-22)
Y=52
StringAlign=Right
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "DeleteTask(1)"]

[MeterTaskCheck2]
Meter=String
Text=□
FontFace=Segoe UI Symbol
FontSize=12.5
FontColor=#Accent#
X=20
Y=74
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(2)"]

[MeterTaskText2]
Meter=String
Text=
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMain#
X=44
Y=75
W=204
H=20
ClipString=1
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(2)"]

[MeterTaskDel2]
Meter=String
Text=×
FontFace=Segoe UI
FontSize=11
FontColor=#TextMuted#
X=(#PanelW#-22)
Y=74
StringAlign=Right
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "DeleteTask(2)"]

[MeterTaskCheck3]
Meter=String
Text=□
FontFace=Segoe UI Symbol
FontSize=12.5
FontColor=#Accent#
X=20
Y=96
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(3)"]

[MeterTaskText3]
Meter=String
Text=
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMain#
X=44
Y=97
W=204
H=20
ClipString=1
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(3)"]

[MeterTaskDel3]
Meter=String
Text=×
FontFace=Segoe UI
FontSize=11
FontColor=#TextMuted#
X=(#PanelW#-22)
Y=96
StringAlign=Right
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "DeleteTask(3)"]

[MeterTaskCheck4]
Meter=String
Text=□
FontFace=Segoe UI Symbol
FontSize=12.5
FontColor=#Accent#
X=20
Y=118
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(4)"]

[MeterTaskText4]
Meter=String
Text=
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMain#
X=44
Y=119
W=204
H=20
ClipString=1
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(4)"]

[MeterTaskDel4]
Meter=String
Text=×
FontFace=Segoe UI
FontSize=11
FontColor=#TextMuted#
X=(#PanelW#-22)
Y=118
StringAlign=Right
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "DeleteTask(4)"]

[MeterTaskCheck5]
Meter=String
Text=□
FontFace=Segoe UI Symbol
FontSize=12.5
FontColor=#Accent#
X=20
Y=140
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(5)"]

[MeterTaskText5]
Meter=String
Text=
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMain#
X=44
Y=141
W=204
H=20
ClipString=1
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(5)"]

[MeterTaskDel5]
Meter=String
Text=×
FontFace=Segoe UI
FontSize=11
FontColor=#TextMuted#
X=(#PanelW#-22)
Y=140
StringAlign=Right
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "DeleteTask(5)"]

[MeterTaskCheck6]
Meter=String
Text=□
FontFace=Segoe UI Symbol
FontSize=12.5
FontColor=#Accent#
X=20
Y=162
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(6)"]

[MeterTaskText6]
Meter=String
Text=
FontFace=#FontUI#
FontSize=10.5
FontColor=#TextMain#
X=44
Y=163
W=204
H=20
ClipString=1
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ToggleTask(6)"]

[MeterTaskDel6]
Meter=String
Text=×
FontFace=Segoe UI
FontSize=11
FontColor=#TextMuted#
X=(#PanelW#-22)
Y=162
StringAlign=Right
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "DeleteTask(6)"]

[MeterAddPill]
Meter=Shape
Shape=Rectangle 20,190,86,24,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #Accent#
AntiAlias=1
MouseOverAction=[!SetOption MeterAddPill Shape "Rectangle 20,190,86,24,10 | Fill Color #AccentDeep# | StrokeWidth 1.2 | Stroke Color #TextMain#"][!Redraw]
MouseLeaveAction=[!SetOption MeterAddPill Shape "Rectangle 20,190,86,24,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #Accent#"][!Redraw]
LeftMouseUpAction=[!CommandMeasure MeasureInputTask "ExecuteBatch 1"]

[MeterAddLabel]
Meter=String
Text=+ Add Task
FontFace=#FontUI#
FontSize=9.5
FontWeight=700
FontColor=#AccentSoft#
X=63
Y=194
StringAlign=Center
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureInputTask "ExecuteBatch 1"]

[MeterClearPill]
Meter=Shape
Shape=Rectangle 182,190,86,24,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #PanelInnerBorder#
AntiAlias=1
MouseOverAction=[!SetOption MeterClearPill Shape "Rectangle 182,190,86,24,10 | Fill Color #PanelInnerFill# | StrokeWidth 1.2 | Stroke Color #AccentSoft#"][!Redraw]
MouseLeaveAction=[!SetOption MeterClearPill Shape "Rectangle 182,190,86,24,10 | Fill Color #PanelInnerFill# | StrokeWidth 1 | Stroke Color #PanelInnerBorder#"][!Redraw]
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ClearCompleted()"]

[MeterClearLabel]
Meter=String
Text=Clear ♥
FontFace=#FontUI#
FontSize=9.5
FontWeight=600
FontColor=#TextSub#
X=225
Y=194
StringAlign=Center
AntiAlias=1
LeftMouseUpAction=[!CommandMeasure MeasureTodoScript "ClearCompleted()"]
'@

Write-RainmeterFile "Todo\Todo.ini" $todoIni

# ==========================================================
# 8. WIDGET 6 — FUNCTIONAL 1-CLICK THEME SWITCHER PILL
# ==========================================================

$accentIni = @'
[Rainmeter]
Update=350
AccurateText=1
DynamicWindowSize=1
BackgroundMode=2
SolidColor=0,0,0,1
Group=PinkPrincess
@Include=#@#ActiveTheme.inc
ToolTipTitle=Pink Princess Theme Switcher
ToolTipText=Left-click for next theme · Right-click for previous theme
MouseOverAction=[!SetOption MeterBadge Shape "Rectangle 4,4,196,52,26 | Fill LinearGradient BgGrad | StrokeWidth 1.8 | Stroke Color #PanelBorderHover#"][!SetOption MeterThemeSub Text "Click to switch theme"][!UpdateMeter MeterBadge][!UpdateMeter MeterThemeSub][!Redraw]
MouseLeaveAction=[!SetOption MeterBadge Shape "Rectangle 4,4,196,52,26 | Fill LinearGradient BgGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#"][!SetOption MeterThemeSub Text "Theme · #ThemeName#"][!UpdateMeter MeterBadge][!UpdateMeter MeterThemeSub][!Redraw]
LeftMouseUpAction=[!CommandMeasure MeasureThemeSwitcher "NextTheme()"]
RightMouseUpAction=[!CommandMeasure MeasureThemeSwitcher "PrevTheme()"]

[Variables]
AutoPlace=1

[MeasureAutoPlace]
Measure=Calc
Formula=#AutoPlace#
IfCondition=MeasureAutoPlace = 1
IfTrueAction=[!Move (#WORKAREAWIDTH#-558) 316][!WriteKeyValue Variables AutoPlace 0]
DynamicVariables=1

[MeasureThemeSwitcher]
Measure=Script
ScriptFile=#@#ThemeSwitcher.lua

[MeasureGlowA]
Measure=Calc
Formula=Round(145 + 100 * Sin(Counter * 0.35))

[MeasureGlowB]
Measure=Calc
Formula=Round(130 + 110 * Sin(Counter * 0.35 + 2.1))

[MeterBadge]
Meter=Shape
Shape=Rectangle 4,4,196,52,26 | Fill LinearGradient BgGrad | StrokeWidth 1.4 | Stroke Color #PanelBorder#
BgGrad=135 | #PanelFillTop# ; 0.0 | #PanelFillBottom# ; 1.0
AntiAlias=1

[MeterSparkleLeft]
Meter=String
Text=✦
FontFace=Segoe UI Symbol
FontSize=14
FontColor=#SparkleColor#,[MeasureGlowA]
X=21
Y=18
AntiAlias=1
DynamicVariables=1

[MeterCrownText]
Meter=String
Text=Pink Princess
FontFace=Segoe Script
FontSize=12
FontColor=#TextMain#
X=102
Y=10
StringAlign=Center
AntiAlias=1

[MeterThemeSub]
Meter=String
Text=Theme · #ThemeName#
FontFace=Segoe UI
FontSize=8.5
FontColor=#AccentSoft#
X=102
Y=34
StringAlign=Center
AntiAlias=1

[MeterSparkleRight]
Meter=String
Text=♡
FontFace=Segoe UI Symbol
FontSize=15
FontColor=#SparkleColor#,[MeasureGlowB]
X=180
Y=17
StringAlign=Center
AntiAlias=1
DynamicVariables=1
'@

Write-RainmeterFile "Accent\Accent.ini" $accentIni

Write-Host ""
Write-Host "ALL REFINED PINKPRINCESS WIDGETS WRITTEN (tasks.txt & ActiveTheme.inc preserved)!"
