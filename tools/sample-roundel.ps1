param([int]$Seconds = 100, [string]$Out)
$id = (Get-Process Roundel).Id
$cores = [Environment]::ProcessorCount
"time,cpu_pct,working_set_mb,private_mb,gpu_util_pct,gpu_dedicated_mb,gpu_shared_mb" | Set-Content $Out
$end = (Get-Date).AddSeconds($Seconds)
$prevCpu = (Get-Process -Id $id).TotalProcessorTime.TotalSeconds
$prevT = Get-Date
while ((Get-Date) -lt $end) {
    $p = Get-Process -Id $id
    $now = Get-Date
    $cpu = $p.TotalProcessorTime.TotalSeconds
    $pct = 100 * ($cpu - $prevCpu) / (($now - $prevT).TotalSeconds * $cores)
    ($prevCpu, $prevT) = ($cpu, $now)
    $g = Get-Counter "\GPU Engine(pid_${id}_*)\Utilization Percentage","\GPU Process Memory(pid_${id}_*)\Dedicated Usage","\GPU Process Memory(pid_${id}_*)\Shared Usage" -ErrorAction SilentlyContinue
    $util = ($g.CounterSamples | Where-Object { $_.Path -like '*utilization percentage' } | Measure-Object CookedValue -Sum).Sum
    $ded = ($g.CounterSamples | Where-Object { $_.Path -like '*dedicated usage' } | Measure-Object CookedValue -Sum).Sum / 1MB
    $shr = ($g.CounterSamples | Where-Object { $_.Path -like '*shared usage' } | Measure-Object CookedValue -Sum).Sum / 1MB
    "{0:HH:mm:ss.fff},{1:F2},{2:F0},{3:F0},{4:F1},{5:F1},{6:F1}" -f $now, $pct, ($p.WorkingSet64 / 1MB), ($p.PrivateMemorySize64 / 1MB), $util, $ded, $shr | Add-Content $Out
}
