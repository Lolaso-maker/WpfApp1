param([string]$Nombre, [string]$Titulo = "", [string]$Proceso = "WpfApp1")
# Captura la ventana de GameStation (o la que contenga $Titulo) y la guarda en Pruebas\Capturas\$Nombre.png
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Text;
public class W {
  public delegate bool EnumProc(IntPtr h, IntPtr p);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr p);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
"@
$ids = (Get-Process $Proceso).Id
$found = $null
[W]::EnumWindows({ param($h, $p)
  $pid2 = 0; [void][W]::GetWindowThreadProcessId($h, [ref]$pid2)
  if ($ids -contains $pid2 -and [W]::IsWindowVisible($h)) {
    $sb = New-Object Text.StringBuilder 256; [void][W]::GetWindowText($h, $sb, 256)
    $t = $sb.ToString()
    if ($t -and ($Titulo -eq "" -or $t -like "*$Titulo*") -and -not $script:found) { $script:found = $h }
  }
  return $true }, [IntPtr]::Zero) | Out-Null
if (-not $found) { throw "Ventana no encontrada" }
$r = New-Object W+RECT
[void][W]::DwmGetWindowAttribute($found, 9, [ref]$r, 16)
$wr = New-Object W+RECT
[void][W]::GetWindowRect($found, [ref]$wr)
$full = New-Object Drawing.Bitmap ($wr.R - $wr.L), ($wr.B - $wr.T)
$g = [Drawing.Graphics]::FromImage($full)
# PrintWindow pinta solo esta ventana, aunque otra ventana la tape
$hdc = $g.GetHdc(); [void][W]::PrintWindow($found, $hdc, 2); $g.ReleaseHdc($hdc)
# Recorta el borde invisible de Windows (zona visible = rectángulo DWM)
$w = $r.R - $r.L; $h = $r.B - $r.T
$bmp = $full.Clone((New-Object Drawing.Rectangle ($r.L - $wr.L), ($r.T - $wr.T), $w, $h), $full.PixelFormat)
$dir = Join-Path $PSScriptRoot "Capturas"; New-Item -ItemType Directory -Force $dir | Out-Null
$bmp.Save((Join-Path $dir "$Nombre.png"), [Drawing.Imaging.ImageFormat]::Png)
"$Nombre.png ${w}x$h"
