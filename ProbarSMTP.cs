// ProbarSMTP - Comprueba los datos de un servidor SMTP paso a paso.
// Compilar con compilar.bat (usa el compilador de C# que trae Windows).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Probar servidor SMTP")]
[assembly: System.Reflection.AssemblyProduct("ProbarSMTP")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyCompany("NID Hotels")]
[assembly: System.Reflection.AssemblyCopyright("Creado por AGR para NID Hotels")]

class SmtpError : Exception { public SmtpError(string m) : base(m) { } }

class Respuesta { public int Codigo; public List<string> Lineas = new List<string>(); public string Ultima; }

class Datos
{
    public string Servidor, Seguridad, Usuario, Clave, De, Para;
    public int Puerto;
    public bool Enviar, IgnorarCert;
}

class ProbadorSmtp
{
    readonly Action<string> log;
    Stream stream;
    StreamReader reader;
    Datos d;

    public ProbadorSmtp(Action<string> log) { this.log = log; }

    Respuesta Leer()
    {
        var r = new Respuesta();
        string linea;
        do
        {
            linea = reader.ReadLine();
            if (linea == null) throw new SmtpError("El servidor cerró la conexión.");
            log("S: " + linea);
            r.Lineas.Add(linea);
        } while (linea.Length >= 4 && linea[3] == '-');
        int c;
        if (linea.Length < 3 || !int.TryParse(linea.Substring(0, 3), out c)) throw new SmtpError("Respuesta no válida: " + linea);
        r.Codigo = c; r.Ultima = linea;
        return r;
    }

    void Enviar(string linea, string mostrar)
    {
        log("C: " + (mostrar ?? linea));
        byte[] b = Encoding.UTF8.GetBytes(linea + "\r\n");
        stream.Write(b, 0, b.Length);
        stream.Flush();
    }

    Respuesta Comando(string linea, int[] esperado, string mostrar = null)
    {
        Enviar(linea, mostrar);
        var r = Leer();
        if (Array.IndexOf(esperado, r.Codigo) < 0) throw new SmtpError("El servidor respondió: " + r.Ultima);
        return r;
    }

    void IniciarTls()
    {
        var ssl = new SslStream(stream, false, (s, cert, cadena, errores) =>
        {
            if (errores == SslPolicyErrors.None) return true;
            log("   AVISO certificado: " + errores);
            return d.IgnorarCert;
        });
        try { ssl.AuthenticateAsClient(d.Servidor, null, SslProtocols.Tls12, false); }
        catch (Exception ex)
        {
            throw new SmtpError("No se pudo establecer TLS. Si el certificado no es válido para '" + d.Servidor +
                "', marque 'Ignorar errores de certificado' o use el nombre exacto del certificado. Detalle: " + ex.Message);
        }
        log("   TLS establecido (" + ssl.SslProtocol + "). Certificado emitido para: " + ssl.RemoteCertificate.Subject);
        stream = ssl;
        reader = new StreamReader(ssl, Encoding.UTF8);
    }

    static string B64(string t) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(t)); }

    public bool Probar(Datos datos)
    {
        d = datos;
        var tcp = new TcpClient();
        try
        {
            log("1) Conectando a " + d.Servidor + ":" + d.Puerto + " ...");
            var ar = tcp.BeginConnect(d.Servidor, d.Puerto, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(10000))
                throw new SmtpError("Tiempo de espera agotado al conectar (10 s). Revise servidor, puerto o cortafuegos.");
            tcp.EndConnect(ar);
            var ns = tcp.GetStream();
            ns.ReadTimeout = 20000; ns.WriteTimeout = 20000;
            stream = ns;
            log("   Conexión TCP correcta.");

            if (d.Seguridad == "SSL/TLS") { log("2) Iniciando SSL/TLS directo ..."); IniciarTls(); }
            else reader = new StreamReader(ns, Encoding.UTF8);

            var r = Leer();
            if (r.Codigo != 220) throw new SmtpError("Saludo inesperado del servidor: " + r.Ultima);
            string ehloCmd = "EHLO " + Environment.MachineName;
            var ehlo = Comando(ehloCmd, new[] { 250 });

            if (d.Seguridad == "STARTTLS" || d.Seguridad == "Auto")
            {
                bool ofrece = ehlo.Lineas.Exists(l => l.ToUpperInvariant().Contains("STARTTLS"));
                if (ofrece)
                {
                    log("2) Iniciando STARTTLS ...");
                    Comando("STARTTLS", new[] { 220 });
                    IniciarTls();
                    ehlo = Comando(ehloCmd, new[] { 250 });
                }
                else if (d.Seguridad == "STARTTLS" || !string.IsNullOrEmpty(d.Usuario))
                    throw new SmtpError("El servidor no ofrece STARTTLS en este puerto" +
                        (d.Seguridad == "Auto" ? "; no se envía la contraseña sin cifrar." : "."));
                else log("2) AVISO: el servidor no ofrece cifrado en este puerto; la conexión va sin cifrar.");
            }

            if (!string.IsNullOrEmpty(d.Usuario))
            {
                log("3) Autenticando como " + d.Usuario + " ...");
                string auth = ehlo.Lineas.Find(l => Regex.IsMatch(l, @"^250[- ]AUTH[ =]", RegexOptions.IgnoreCase));
                if (auth == null) throw new SmtpError("El servidor no ofrece autenticación en esta conexión (pruebe con STARTTLS o SSL/TLS).");
                try
                {
                    if (Regex.IsMatch(auth, @"\bPLAIN\b", RegexOptions.IgnoreCase))
                        Comando("AUTH PLAIN " + B64("\0" + d.Usuario + "\0" + d.Clave), new[] { 235 }, "AUTH PLAIN ********");
                    else if (Regex.IsMatch(auth, @"\bLOGIN\b", RegexOptions.IgnoreCase))
                    {
                        Comando("AUTH LOGIN", new[] { 334 });
                        Comando(B64(d.Usuario), new[] { 334 }, "(usuario en base64)");
                        Comando(B64(d.Clave), new[] { 235 }, "********");
                    }
                    else throw new SmtpError("Métodos de autenticación no soportados por este programa: " + auth);
                }
                catch (SmtpError ex)
                {
                    throw new SmtpError("Autenticación fallida. Revise usuario y contraseña (algunos proveedores exigen 'contraseña de aplicación'). " + ex.Message);
                }
                log("   Autenticación correcta.");
            }
            else log("3) Sin usuario: se omite la autenticación.");

            if (d.Enviar)
            {
                log("4) Enviando correo de prueba a " + d.Para + " ...");
                Comando("MAIL FROM:<" + d.De + ">", new[] { 250 });
                Comando("RCPT TO:<" + d.Para + ">", new[] { 250, 251 });
                Comando("DATA", new[] { 354 });
                string fecha = DateTime.UtcNow.ToString("ddd, dd MMM yyyy HH:mm:ss +0000", CultureInfo.InvariantCulture);
                foreach (string l in new[] {
                    "From: <" + d.De + ">", "To: <" + d.Para + ">", "Subject: Prueba de servidor SMTP",
                    "Date: " + fecha, "MIME-Version: 1.0", "Content-Type: text/plain; charset=utf-8", "",
                    "Correo de prueba enviado por ProbarSMTP.",
                    "Servidor: " + d.Servidor + ":" + d.Puerto + " (" + d.Seguridad + ")",
                    "Equipo: " + Environment.MachineName })
                    Enviar(l, null);
                Comando(".", new[] { 250 });
                log("   Correo aceptado por el servidor.");
            }

            try { Comando("QUIT", new[] { 221 }); } catch { }
            log("");
            log("=== PRUEBA SUPERADA: los datos del servidor SMTP funcionan ===");
            return true;
        }
        catch (Exception ex)
        {
            log("");
            log("=== ERROR: " + ex.Message);
            return false;
        }
        finally { tcp.Close(); }
    }
}

