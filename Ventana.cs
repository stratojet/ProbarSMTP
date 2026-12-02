// Ventana de ProbarSMTP: permite probar varios puertos SMTP de una vez.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class Ventana : Form
{
    // Puertos típicos de SMTP y su seguridad habitual
    static readonly int[] PuertosTipicos = { 25, 465, 587, 2525 };
    static readonly string[] TextosPuertos = { "25", "465 (SSL)", "587", "2525" };
    static readonly string[] SeguridadPuertos = { "Auto", "SSL/TLS", "STARTTLS", "Auto" };
    static readonly bool[] MarcadosInicio = { true, true, true, false };

    TextBox txtServidor = new TextBox(), txtUsuario = new TextBox(), txtClave = new TextBox(),
            txtDe = new TextBox(), txtPara = new TextBox(), txtLog = new TextBox();
    List<CheckBox> chkPuertos = new List<CheckBox>();
    CheckBox chkOtro = new CheckBox(), chkCert = new CheckBox(), chkEnviar = new CheckBox();
    NumericUpDown numOtro = new NumericUpDown();
    ComboBox cmbOtroSeg = new ComboBox();
    Button btn = new Button();
    Label lblEstado = new Label();
    ToolTip ayuda = new ToolTip();
    int y = 15;

    void Etiqueta(string texto)
    {
        Controls.Add(new Label { Text = texto, Location = new Point(15, y + 3), AutoSize = true });
    }

    void Fila(string etiqueta, Control c)
    {
        Etiqueta(etiqueta);
        c.Location = new Point(150, y); c.Width = 300;
        Controls.Add(c);
        y += 32;
    }

    public Ventana()
    {
        Text = "Probar servidor SMTP";
        Font = new Font("Segoe UI", 9);
        ClientSize = new Size(625, 720);
        StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        Fila("Servidor SMTP:", txtServidor);

        // Puertos típicos (se pueden marcar varios)
        Etiqueta("Puertos a probar:");
        int x = 150;
        for (int i = 0; i < PuertosTipicos.Length; i++)
        {
            var c = new CheckBox { Text = TextosPuertos[i], Checked = MarcadosInicio[i], AutoSize = true, Location = new Point(x, y) };
            ayuda.SetToolTip(c, i == 1 ? "SSL/TLS directo" : "STARTTLS (en 25 y 2525 solo si el servidor lo ofrece)");
            chkPuertos.Add(c); Controls.Add(c);
            x += c.PreferredSize.Width + 12;
        }
        y += 30;

        // Puerto personalizado
        chkOtro.Text = "Otro:"; chkOtro.AutoSize = true; chkOtro.Location = new Point(150, y + 2);
        Controls.Add(chkOtro);
        numOtro.Minimum = 1; numOtro.Maximum = 65535; numOtro.Value = 8025; numOtro.Width = 75;
        numOtro.Location = new Point(210, y); numOtro.Enabled = false;
        Controls.Add(numOtro);
        cmbOtroSeg.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbOtroSeg.Items.AddRange(new object[] { "STARTTLS", "SSL/TLS", "Ninguna" });
        cmbOtroSeg.SelectedIndex = 0; cmbOtroSeg.Width = 100;
        cmbOtroSeg.Location = new Point(295, y); cmbOtroSeg.Enabled = false;
        Controls.Add(cmbOtroSeg);
        chkOtro.CheckedChanged += (s, e) => { numOtro.Enabled = cmbOtroSeg.Enabled = chkOtro.Checked; };
        y += 34;

        Fila("Usuario:", txtUsuario);
        txtClave.UseSystemPasswordChar = true;
        Fila("Contraseña:", txtClave);
        chkCert.Text = "Ignorar errores de certificado"; Fila("", chkCert);
        chkEnviar.Text = "Enviar también un correo de prueba"; Fila("", chkEnviar);
        txtDe.Enabled = false; Fila("De (remitente):", txtDe);
        txtPara.Enabled = false; Fila("Para (destino):", txtPara);
        chkEnviar.CheckedChanged += (s, e) =>
        {
            txtDe.Enabled = txtPara.Enabled = chkEnviar.Checked;
            if (chkEnviar.Checked && txtDe.Text == "") txtDe.Text = txtUsuario.Text;
        };

        btn.Text = "Probar"; btn.Size = new Size(120, 30); btn.Location = new Point(150, y);
        btn.Click += (s, e) => Probar();
        Controls.Add(btn);
        AcceptButton = btn;
        lblEstado.Location = new Point(285, y + 6); lblEstado.AutoSize = true;
        lblEstado.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        Controls.Add(lblEstado);
        y += 42;

        txtLog.Multiline = true; txtLog.ScrollBars = ScrollBars.Vertical; txtLog.ReadOnly = true;
        txtLog.Font = new Font("Consolas", 9);
        txtLog.Location = new Point(15, y);
        txtLog.Size = new Size(ClientSize.Width - 30, ClientSize.Height - y - 38);
        txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(txtLog);

        var lblCredito = new Label
        {
            Text = "Creado por AGR para NID Hotels",
            AutoSize = false, TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            Location = new Point(15, ClientSize.Height - 30), Size = new Size(ClientSize.Width - 30, 20),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        Controls.Add(lblCredito);
    }

    void Escribir(string t) { txtLog.AppendText(t + "\r\n"); Application.DoEvents(); }

    void Probar()
    {
        if (txtServidor.Text.Trim() == "") { MessageBox.Show("Indique el servidor SMTP."); return; }
        if (chkEnviar.Checked && (txtDe.Text.Trim() == "" || txtPara.Text.Trim() == ""))
        { MessageBox.Show("Para enviar un correo de prueba indique remitente y destino."); return; }

        // Lista de puertos marcados con su seguridad
        var puertos = new List<KeyValuePair<int, string>>();
        for (int i = 0; i < chkPuertos.Count; i++)
            if (chkPuertos[i].Checked) puertos.Add(new KeyValuePair<int, string>(PuertosTipicos[i], SeguridadPuertos[i]));
        if (chkOtro.Checked) puertos.Add(new KeyValuePair<int, string>((int)numOtro.Value, (string)cmbOtroSeg.SelectedItem));
        if (puertos.Count == 0) { MessageBox.Show("Marque al menos un puerto."); return; }

        btn.Enabled = false;
        txtLog.Clear();
        lblEstado.Text = "Probando..."; lblEstado.ForeColor = Color.Black;
        Cursor = Cursors.WaitCursor;

        var resumen = new List<string>();
        int correctos = 0;
        bool correoEnviado = false;
        foreach (var p in puertos)
        {
            string seg = p.Value == "Auto" ? "STARTTLS si se ofrece" : p.Value;
            Escribir("################ PUERTO " + p.Key + " (" + seg + ") ################");
            bool enviar = chkEnviar.Checked && !correoEnviado;   // el correo se envía solo una vez
            bool ok = new ProbadorSmtp(Escribir).Probar(new Datos
            {
                Servidor = txtServidor.Text.Trim(), Puerto = p.Key, Seguridad = p.Value,
                Usuario = txtUsuario.Text.Trim(), Clave = txtClave.Text, IgnorarCert = chkCert.Checked,
                Enviar = enviar, De = txtDe.Text.Trim(), Para = txtPara.Text.Trim()
            });
            if (ok) { correctos++; if (enviar) correoEnviado = true; }
            resumen.Add(string.Format("  Puerto {0,-5} {1,-22} {2}", p.Key, seg, ok ? "CORRECTO" : "FALLO"));
            Escribir("");
        }

        Escribir("====================== RESUMEN ======================");
        foreach (string r in resumen) Escribir(r);
        if (chkEnviar.Checked) Escribir(correoEnviado ? "  Correo de prueba enviado." : "  No se pudo enviar el correo de prueba.");

        Cursor = Cursors.Default;
        if (correctos == puertos.Count) { lblEstado.Text = puertos.Count == 1 ? "Correcto" : "Todos correctos"; lblEstado.ForeColor = Color.Green; }
        else if (correctos == 0) { lblEstado.Text = "Error en todos"; lblEstado.ForeColor = Color.Red; }
        else { lblEstado.Text = correctos + " de " + puertos.Count + " correctos"; lblEstado.ForeColor = Color.DarkOrange; }
        btn.Enabled = true;
    }
}

static class Programa
{
    [STAThread]
    static int Main(string[] args)
    {
        // Modo sin ventana (opcional): ProbarSMTP.exe servidor puerto STARTTLS|SSL/TLS|Auto|Ninguna [usuario clave]
        if (args.Length >= 3)
        {
            var d = new Datos { Servidor = args[0], Puerto = int.Parse(args[1]), Seguridad = args[2] };
            if (args.Length >= 5) { d.Usuario = args[3]; d.Clave = args[4]; }
            return new ProbadorSmtp(Console.WriteLine).Probar(d) ? 0 : 1;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Ventana());
        return 0;
    }
}
