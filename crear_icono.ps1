# Genera icono.ico (sobre de correo con un check verde) en varios tamanos.
Add-Type -AssemblyName System.Drawing
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path

function New-RoundRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc($x, $y, 2*$r, 2*$r, 180, 90)
    $p.AddArc($x + $w - 2*$r, $y, 2*$r, 2*$r, 270, 90)
    $p.AddArc($x + $w - 2*$r, $y + $h - 2*$r, 2*$r, 2*$r, 0, 90)
    $p.AddArc($x, $y + $h - 2*$r, 2*$r, 2*$r, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconoBitmap([int]$n) {
    $bmp = New-Object System.Drawing.Bitmap($n, $n, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($n / 256.0, $n / 256.0)   # se dibuja siempre sobre 256x256

    # Fondo: cuadrado redondeado con degradado azul-violeta
    $fondo = New-RoundRect 8 8 240 240 52
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(8, 8)), (New-Object System.Drawing.PointF(248, 248)),
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248), [System.Drawing.Color]::FromArgb(255, 99, 72, 230))
    $g.FillPath($grad, $fondo)
    # Brillo suave en la mitad superior
    $brillo = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(40, 255, 255, 255))
    $g.SetClip($fondo); $g.FillEllipse($brillo, -60, -150, 376, 290); $g.ResetClip()

    # Sombra del sobre
    $sombra = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(60, 20, 20, 80))
    $g.FillPath($sombra, (New-RoundRect 42 74 172 120 16))
    # Sobre blanco
    $sobre = New-RoundRect 38 66 172 120 16
    $g.FillPath([System.Drawing.Brushes]::White, $sobre)
    # Solapa del sobre
    $lapiz = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 99, 102, 241), 10)
    $lapiz.LineJoin = 'Round'; $lapiz.StartCap = 'Round'; $lapiz.EndCap = 'Round'
    $g.SetClip($sobre)
    $g.DrawLines($lapiz, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF(46, 76)), (New-Object System.Drawing.PointF(124, 136)), (New-Object System.Drawing.PointF(202, 76))))
    $g.ResetClip()

    # Circulo verde con check
    $g.FillEllipse([System.Drawing.Brushes]::White, 140, 140, 100, 100)
    $verde = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(148, 148)), (New-Object System.Drawing.PointF(232, 232)),
        [System.Drawing.Color]::FromArgb(255, 74, 222, 128), [System.Drawing.Color]::FromArgb(255, 22, 163, 74))
    $g.FillEllipse($verde, 148, 148, 84, 84)
    $check = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 13)
    $check.StartCap = 'Round'; $check.EndCap = 'Round'; $check.LineJoin = 'Round'
    $g.DrawLines($check, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF(168, 191)), (New-Object System.Drawing.PointF(184, 207)), (New-Object System.Drawing.PointF(213, 174))))

    $g.Dispose()
    return $bmp
}

$tamanos = 256, 64, 48, 32, 24, 16
$pngs = foreach ($t in $tamanos) {
    $b = New-IconoBitmap $t
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    if ($t -eq 256) { $b.Save((Join-Path $dir 'icono.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $b.Dispose()
    ,$ms.ToArray()
}

# Escribe el .ico (imagenes PNG dentro, valido desde Windows Vista)
$fs = [System.IO.File]::Create((Join-Path $dir 'icono.ico'))
$w = New-Object System.IO.BinaryWriter($fs)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$tamanos.Count)
$offset = 6 + 16 * $tamanos.Count
for ($i = 0; $i -lt $tamanos.Count; $i++) {
    $t = $tamanos[$i]; $lado = if ($t -ge 256) { 0 } else { $t }
    $w.Write([byte]$lado); $w.Write([byte]$lado); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write([byte[]]$p) }
$w.Close()
"icono.ico generado"
