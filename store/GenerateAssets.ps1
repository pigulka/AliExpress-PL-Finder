# Generate original geometric search icons at exact manifest dimensions.
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$assets = Join-Path $PSScriptRoot 'Assets'
New-Item -ItemType Directory -Force $assets | Out-Null
foreach ($item in @(@{Name='StoreLogo';Size=50},@{Name='Square150x150Logo';Size=150},@{Name='Square44x44Logo';Size=44})) {
  $n = [int]$item.Size
  $bmp = [System.Drawing.Bitmap]::new($n,$n)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.Clear([System.Drawing.Color]::FromArgb(21,29,38))
  $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(238,246,250),[single]($n*0.075))
  $accent = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(62,185,225),[single]($n*0.09))
  $g.DrawEllipse($pen,[single]($n*0.18),[single]($n*0.16),[single]($n*0.46),[single]($n*0.46))
  $g.DrawLine($accent,[single]($n*0.59),[single]($n*0.57),[single]($n*0.80),[single]($n*0.79))
  $pen.Dispose(); $accent.Dispose(); $g.Dispose()
  $bmp.Save((Join-Path $assets ($item.Name+'.png')),[System.Drawing.Imaging.ImageFormat]::Png)
  $bmp.Dispose()
}
