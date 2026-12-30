// ============ GRAVADOR LEVE (.exe nativo) - VERSÃO 1 ============
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ScreenRecorderLib;

class Gravador : Form
{
    // ---------- CORES (mude só aqui) ----------
    // Azul-petróleo #0F6E73 | Azul #1D4ED8 | Roxo #6D28D9 | Rosa #BE185D | Verde #15803D
    static readonly Color Fundo = ColorTranslator.FromHtml("#EEF3F4");
    static readonly Color Principal = ColorTranslator.FromHtml("#0F6E73");
    static readonly Color Marca = ColorTranslator.FromHtml("#F87171"); // seleção (vermelho claro)

    // ---------- TEXTOS (troque à vontade) ----------
    const string Titulo = "Gravador de Tela";
    const string Subtitulo = "Grave a área que quiser, com áudio";
    const string Frase = "Grave seus melhores momentos!";

    readonly FlowLayoutPanel coluna = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
    readonly LinkLabel ajuda = new LinkLabel { AutoSize = true };
    readonly Label passos = new Label { AutoSize = true, Visible = false, ForeColor = Color.DimGray };
    readonly CheckBox microfone = new CheckBox { Text = "Gravar também o meu microfone", AutoSize = true };
    readonly Button escolher, gravar, parar, nova, baixar;
    readonly Label status = new Label { AutoSize = true };
    readonly PictureBox previa = new PictureBox { SizeMode = PictureBoxSizeMode.StretchImage, Visible = false, Cursor = Cursors.Cross };
    readonly Timer relogio = new Timer { Interval = 500 };

    Recorder rec;
    Rectangle area = Rectangle.Empty, antes;
    Point inicio;
    bool arrastando, esq, dir, cima, baixo, mover;
    DateTime comeco;
    string arquivo;

    Gravador()
    {
        Text = Titulo; BackColor = Fundo; Font = new Font("Segoe UI", 10);
        Size = new Size(900, 750); WindowState = FormWindowState.Maximized;
        Controls.Add(coluna);

        Texto(Titulo, 18, FontStyle.Bold);
        Texto(Subtitulo, 10, FontStyle.Regular);
        ajuda.Text = "Mostrar explicação de como usar"; ajuda.LinkColor = Principal;
        ajuda.LinkClicked += (s, e) => { passos.Visible = !passos.Visible; ajuda.Text = passos.Visible ? "Ocultar explicação" : "Mostrar explicação de como usar"; };
        passos.Text = "1. Deixe o YouTube aberto na tela.\n2. Clique em Escolher tela.\n3. O gravador some um instante e tira uma foto da tela.\n4. Marque a área arrastando o mouse (ajuste pelas alças).\n5. Clique em Gravar: ele se minimiza.\n6. Dê play no vídeo.\n7. Volte ao gravador pela barra de tarefas e clique em Parar.\n8. Clique em Baixar vídeo.";
        coluna.Controls.Add(ajuda); coluna.Controls.Add(passos); coluna.Controls.Add(microfone);

        var botoes = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        escolher = Botao("Escolher tela", botoes); gravar = Botao("Gravar", botoes);
        parar = Botao("Parar", botoes); nova = Botao("Nova gravação", botoes);
        coluna.Controls.Add(botoes); coluna.Controls.Add(status);
        baixar = Botao("Baixar vídeo", coluna); baixar.Visible = false;
        coluna.Controls.Add(previa);
        Texto(Frase, 9, FontStyle.Italic);
        gravar.Enabled = parar.Enabled = nova.Enabled = false;

        escolher.Click += (s, e) => Fotografar();
        gravar.Click += (s, e) => Gravar();
        parar.Click += (s, e) => { parar.Enabled = false; relogio.Stop(); status.Text = "Finalizando..."; rec.Stop(); };
        nova.Click += (s, e) => { baixar.Visible = false; nova.Enabled = false; gravar.Enabled = true; previa.Visible = true; status.Text = "Ajuste a área ou clique em Gravar."; };
        baixar.Click += (s, e) => Baixar();
        relogio.Tick += (s, e) => { var t = DateTime.Now - comeco; status.Text = "● Gravando... " + ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00"); };
        previa.MouseDown += Apertar; previa.MouseMove += Arrastar; previa.MouseUp += (s, e) => { arrastando = false; if (area.Width < 20 || area.Height < 20) area = Rectangle.Empty; previa.Invalidate(); };
        previa.Paint += Desenhar;
        Resize += (s, e) => Ajustar();
        Shown += (s, e) => Ajustar();
    }

    void Texto(string t, float tamanho, FontStyle estilo)
    {
        coluna.Controls.Add(new Label { Text = t, AutoSize = true, Font = new Font("Segoe UI", tamanho, estilo) });
    }

    // todos os botões com o mesmo tamanho
    Button Botao(string texto, Control onde)
    {
        var b = new Button { Text = texto, Size = new Size(160, 44), FlatStyle = FlatStyle.Flat, BackColor = Principal, ForeColor = Color.White };
        onde.Controls.Add(b);
        return b;
    }

    // centraliza o conteúdo e ajusta o tamanho da foto
    void Ajustar()
    {
        coluna.Padding = new Padding(Math.Max(10, (ClientSize.Width - 860) / 2), 10, 0, 10);
        if (previa.Image == null) return;
        int w = Math.Min(840, Math.Max(200, ClientSize.Width - 40));
        previa.Size = new Size(w, w * previa.Image.Height / previa.Image.Width);
        previa.Invalidate();
    }

    // ---------- ESCOLHER TELA: some, fotografa a tela e volta ----------
    async void Fotografar()
    {
        WindowState = FormWindowState.Minimized;
        await System.Threading.Tasks.Task.Delay(900);
        Rectangle t = Screen.PrimaryScreen.Bounds;
        var foto = new Bitmap(t.Width, t.Height);
        using (var g = Graphics.FromImage(foto)) g.CopyFromScreen(t.Location, Point.Empty, t.Size);
        WindowState = FormWindowState.Maximized;
        previa.Image = foto; previa.Visible = true; area = Rectangle.Empty;
        gravar.Enabled = true; baixar.Visible = false;
        status.Text = "Arraste o mouse em volta do vídeo (sem marcar = tela toda).";
        Ajustar();
    }

    // ---------- MARCAR E AJUSTAR A ÁREA (medidas reais da tela) ----------
    float Escala() { return (float)previa.Image.Width / previa.Width; }
    Point Real(Point p)
    {
        return new Point(Math.Max(0, Math.Min(previa.Image.Width, (int)(p.X * Escala()))), Math.Max(0, Math.Min(previa.Image.Height, (int)(p.Y * Escala()))));
    }
    void Apertar(object s, MouseEventArgs e)
    {
        Point p = Real(e.Location); int f = (int)(12 * Escala());
        inicio = p; antes = area; arrastando = true;
        bool perto = !area.IsEmpty && Rectangle.Inflate(area, f, f).Contains(p);
        esq = perto && Math.Abs(p.X - area.Left) <= f; dir = perto && Math.Abs(p.X - area.Right) <= f;
        cima = perto && Math.Abs(p.Y - area.Top) <= f; baixo = perto && Math.Abs(p.Y - area.Bottom) <= f;
        mover = perto && !(esq || dir || cima || baixo);
    }
    void Arrastar(object s, MouseEventArgs e)
    {
        if (!arrastando) return;
        Point p = Real(e.Location);
        if (mover)
        {
            area.X = Math.Max(0, Math.Min(previa.Image.Width - antes.Width, antes.X + p.X - inicio.X));
            area.Y = Math.Max(0, Math.Min(previa.Image.Height - antes.Height, antes.Y + p.Y - inicio.Y));
        }
        else
        {
            bool alca = esq || dir || cima || baixo;
            int x1 = alca ? (esq ? p.X : antes.Left) : inicio.X, x2 = alca ? (dir ? p.X : antes.Right) : p.X;
            int y1 = alca ? (cima ? p.Y : antes.Top) : inicio.Y, y2 = alca ? (baixo ? p.Y : antes.Bottom) : p.Y;
            area = Rectangle.FromLTRB(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));
        }
        previa.Invalidate();
    }
    void Desenhar(object s, PaintEventArgs e)
    {
        if (area.IsEmpty || previa.Image == null) return;
        float k = 1 / Escala(), x = area.X * k, y = area.Y * k, w = area.Width * k, h = area.Height * k;
        using (var caneta = new Pen(Marca, 3)) e.Graphics.DrawRectangle(caneta, x, y, w, h);
        using (var tinta = new SolidBrush(Marca))
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (i != 1 || j != 1) e.Graphics.FillRectangle(tinta, x + w * i / 2 - 5, y + h * j / 2 - 5, 10, 10);
    }

    // ---------- GRAVAR ----------
    void Gravar()
    {
        var saida = new OutputOptions { RecorderMode = RecorderMode.Video };
        // o vídeo precisa de medidas pares
        if (!area.IsEmpty) saida.SourceRect = new ScreenRect(area.X, area.Y, area.Width / 2 * 2, area.Height / 2 * 2);
        var opcoes = new RecorderOptions
        {
            SourceOptions = new SourceOptions { RecordingSources = new List<RecordingSourceBase> { new DisplayRecordingSource(DisplayRecordingSource.MainMonitor) } },
            OutputOptions = saida,
            AudioOptions = new AudioOptions { IsAudioEnabled = true, IsOutputDeviceEnabled = true, IsInputDeviceEnabled = microfone.Checked },
            // PESO DA GRAVAÇÃO: quadros por segundo e qualidade (troque os números)
            VideoEncoderOptions = new VideoEncoderOptions { Framerate = 20, Quality = 70, IsHardwareEncodingEnabled = true, Encoder = new H264VideoEncoder { BitrateMode = H264BitrateControlMode.Quality } }
        };
        rec = Recorder.CreateRecorder(opcoes);
        rec.OnRecordingComplete += (s, e) => BeginInvoke((Action)(() => Terminar("Pronto! Clique em Baixar vídeo.", true)));
        rec.OnRecordingFailed += (s, e) => BeginInvoke((Action)(() => Terminar("Erro na gravação: " + e.Error, false)));
        arquivo = Path.Combine(Path.GetTempPath(), "gravacao-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".mp4");
        gravar.Enabled = escolher.Enabled = nova.Enabled = false; parar.Enabled = true;
        previa.Visible = false; baixar.Visible = false;
        comeco = DateTime.Now; relogio.Start();
        WindowState = FormWindowState.Minimized;
        rec.Record(arquivo);
    }
    void Terminar(string aviso, bool ok)
    {
        relogio.Stop(); status.Text = aviso; previa.Visible = true;
        escolher.Enabled = nova.Enabled = true; parar.Enabled = false; baixar.Visible = ok;
        WindowState = FormWindowState.Maximized;
    }
    void Baixar()
    {
        using (var d = new SaveFileDialog { FileName = Path.GetFileName(arquivo), Filter = "Vídeo MP4|*.mp4" })
            if (d.ShowDialog() == DialogResult.OK) { File.Copy(arquivo, d.FileName, true); status.Text = "Vídeo salvo!"; }
    }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware(); // usa o tamanho real da tela
        Application.EnableVisualStyles();
        Application.Run(new Gravador());
    }
}
