# ProbarSMTP

Herramienta sencilla para Windows que comprueba si los datos de un servidor SMTP funcionan.

*Creado por AGR para NID Hotels.*

## Qué hace

Prueba uno o varios puertos (25, 465, 587, 2525 y uno personalizado) y, en cada uno, comprueba paso a paso:

1. **Conexión** al servidor y puerto.
2. **Cifrado TLS** (STARTTLS o SSL/TLS directo) y el certificado del servidor.
3. **Autenticación** con usuario y contraseña (AUTH PLAIN / LOGIN). La contraseña nunca se muestra en el registro.
4. Opcionalmente, **envía un correo de prueba**, una sola vez y por el primer puerto que funcione.

Al final muestra un resumen con el resultado de cada puerto.

| Puerto | Seguridad |
|--------|-----------|
| 25     | STARTTLS si el servidor lo ofrece |
| 465    | SSL/TLS directo |
| 587    | STARTTLS obligatorio |
| 2525   | STARTTLS si el servidor lo ofrece |

Si un puerto no ofrece cifrado y se ha indicado usuario, la prueba se detiene sin enviar la contraseña en claro.

## Uso

Descarga `ProbarSMTP.exe` desde **Releases** y ábrelo con doble clic. No necesita instalación (usa .NET Framework 4, incluido en Windows 10/11).

También tiene un modo sin ventana:

```
ProbarSMTP.exe servidor puerto STARTTLS|SSL/TLS|Auto|Ninguna [usuario clave]
```

## Compilar

Ejecuta `compilar.bat`. Usa el compilador de C# que trae Windows; no hace falta Visual Studio.
Si en el usuario actual está el certificado de firma, el `.exe` se firma automáticamente (`firmar.ps1`).

## Firma y certificado

El ejecutable está firmado con un certificado propio ("BENISOL S.L. (herramientas internas)").
Para que un PC confíe en esa firma, ejecuta `instalar_certificado.bat` **como administrador**,
con `BENISOL_firma.cer` en la misma carpeta. El `.cer` solo contiene la parte pública del certificado.

## Archivos

| Archivo | Descripción |
|---------|-------------|
| `ProbarSMTP.cs` | Lógica de la prueba SMTP |
| `Ventana.cs` | Ventana del programa |
| `compilar.bat` | Compila y firma el ejecutable |
| `firmar.ps1` | Firma el ejecutable |
| `icono.ico` / `crear_icono.ps1` | Icono del programa y el script que lo genera |
| `instalar_certificado.bat` / `BENISOL_firma.cer` | Instalación del certificado de confianza |
