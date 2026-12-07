using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Path = Avalonia.Controls.Shapes.Path;

namespace SyxPrompt;

public partial class MainWindow : Window
{
    readonly Config cfg;
    readonly string? claudePath;
    readonly Os os = Launch.Current;
    string filePath;
    bool sync, compact;
    IDisposable? toastTimer;

    // Paths are case-insensitive on the default Windows and macOS file systems.
    StringComparison PathCmp => os == Os.Linux ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    string Mod => os == Os.MacOS ? "⌘" : "Ctrl+";

    public MainWindow() : this([]) { }

    public MainWindow(string[] args)
    {
        InitializeComponent();
        cfg = Config.Load();

        claudePath = Launch.FindClaude(os);
        if (claudePath == null)
        {
            Warn.IsVisible = true;
            WarnText.Text = "Claude Code não encontrado. Instale em claude.com/claude-code. O painel vai tentar rodar \"claude\" mesmo assim.";
        }

        filePath = cfg.PromptFile;
        if (args.Length > 0 && File.Exists(args[0])) filePath = System.IO.Path.GetFullPath(args[0]);
        Wire();
        DirBox.Text = cfg.WorkDir;
        BuildModelCards();
        ModelBox.Text = cfg.Model;
        (cfg.Mode == "append" ? ModeAppend : ModeReplace).IsChecked = true;
        UpdateModeHint();
        BuildRecents();
        UpdateFile();
        FooterHint.Text = $"Enter para abrir  ·  {Mod}O para procurar  ·  Esc para fechar";
        ToolTip.SetTip(BtnBrowse, $"Procurar arquivo ({Mod}O)");
        Dispatcher.UIThread.UnhandledException += (_, e) => { e.Handled = true; ShowToast("Erro: " + e.Exception.Message, true); };
    }

    // ---------------------------------------------------------- responsive layout

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        // Never open taller or wider than the screen's usable area.
        if (Screens.ScreenFromWindow(this) is { } s)
        {
            MaxHeight = s.WorkingArea.Height / s.Scaling;
            MaxWidth = s.WorkingArea.Width / s.Scaling;
            Width = Math.Min(Width, MaxWidth);
        }
        ApplyResponsive(Bounds.Size);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        ApplyResponsive(e.NewSize);
    }

    void ApplyResponsive(Size size)
    {
        double w = size.Width, h = size.Height;
        ModelGrid.Columns = w < 560 ? 2 : 4;
        Subtitle.IsVisible = w >= 470;
        BrowseLabel.IsVisible = DirLabel.IsVisible = w >= 520;
        ModelHint.IsVisible = w >= 540;
        BypassLabel.Text = w < 500 ? "Bypass ativo" : "Bypass permissions sempre ativo";

        // While sizing to content the window shrinks with compact mode, so judge by the screen space instead.
        double room = SizeToContent == SizeToContent.Height ? MaxHeight : h;
        bool c = room < (compact ? 800 : 740); // hysteresis so it doesn't flicker at the boundary
        if (c != compact)
        {
            compact = c;
            ModeHint.IsVisible = FooterHint.IsVisible = !compact;
            UpdateFile();
        }
    }

    // ---------------------------------------------------------- events

    void Wire()
    {
        // Tunnel so Enter launches even while a text box has focus; buttons keep Enter for themselves.
        AddHandler(KeyDownEvent, (_, e) =>
        {
            bool mod = e.KeyModifiers == (os == Os.MacOS ? KeyModifiers.Meta : KeyModifiers.Control);
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            else if (e.Key == Key.Enter && FocusManager?.GetFocusedElement() is not Button) { _ = LaunchAsync(); e.Handled = true; }
            else if (e.Key == Key.O && mod) { _ = BrowseAsync(); e.Handled = true; }
        }, RoutingStrategies.Tunnel);

        BtnBrowse.Click += (_, _) => _ = BrowseAsync();
        Drop.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == MouseButton.Left) _ = BrowseAsync(); };
        Drop.PointerEntered += (_, _) => Drop.BorderBrush = Brush(FileOk() ? "#4A4653" : "#E07A5F");
        Drop.PointerExited += (_, _) => SetDropHot(false);
        BtnEdit.Click += async (_, _) =>
        {
            if (!await Launcher.LaunchFileInfoAsync(new System.IO.FileInfo(filePath)))
                ShowToast("Nenhum app padrão para abrir este arquivo", true);
        };

        AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            bool ok = e.DataTransfer.Contains(DataFormat.File);
            e.DragEffects = ok ? DragDropEffects.Copy : DragDropEffects.None;
            SetDropHot(ok);
        });
        AddHandler(DragDrop.DragLeaveEvent, (_, _) => SetDropHot(false));
        AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            SetDropHot(false);
            string? p = e.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath();
            if (p == null) return;
            if (File.Exists(p)) { SetFile(p); ShowToast("Arquivo carregado", false); }
            else ShowToast("Solte um arquivo, não uma pasta", true);
        });

        ModelBox.TextChanged += (_, _) =>
        {
            if (sync) return;
            sync = true;
            string t = ModelBox.Text?.Trim() ?? "";
            foreach (var rb in ModelGrid.Children.OfType<RadioButton>()) rb.IsChecked = (string?)rb.Tag == t;
            sync = false;
            UpdateCmd();
        };

        ModeReplace.IsCheckedChanged += (_, _) => { if (ModeReplace.IsChecked == true) SetMode("replace"); };
        ModeAppend.IsCheckedChanged += (_, _) => { if (ModeAppend.IsChecked == true) SetMode("append"); };

        DirBox.TextChanged += (_, _) => UpdateCmd();
        BtnDir.Click += async (_, _) =>
        {
            try
            {
                var start = await StorageProvider.TryGetFolderFromPathAsync(Dir());
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "Escolha a pasta de trabalho",
                    SuggestedStartLocation = start,
                });
                if (picked.FirstOrDefault()?.TryGetLocalPath() is { } p) DirBox.Text = p;
            }
            catch (Exception ex) { ShowToast("Erro ao abrir seletor: " + ex.Message, true); }
        };

        BtnCopy.Click += async (_, _) =>
        {
            try
            {
                await Clipboard!.SetTextAsync(Launch.CopyText(Request(), os));
                ShowToast("Comando copiado", false);
            }
            catch (Exception) { ShowToast("Não foi possível copiar", true); }
        };

        BtnLaunch.Click += (_, _) => _ = LaunchAsync();
    }

    // ---------------------------------------------------------- UI helpers

    static IBrush Brush(string hex) => SolidColorBrush.Parse(hex);

    string Dir() => DirBox.Text?.Trim() ?? "";
    string Model() => ModelBox.Text?.Trim() ?? "";
    LaunchRequest Request() => new(filePath, Model(), Dir(), cfg.Mode == "append");
    bool FileOk() => !string.IsNullOrEmpty(filePath) && File.Exists(filePath);

    void SetMode(string mode) { cfg.Mode = mode; UpdateModeHint(); UpdateCmd(); }

    void SetDropHot(bool hot)
    {
        Drop.BorderBrush = Brush(hot ? "#E07A5F" : "#38353F");
        Drop.Background = Brush(hot ? "#1F1613" : "#121116");
    }

    void BuildModelCards()
    {
        ModelGrid.Children.Clear();
        foreach (var m in cfg.Models)
        {
            string name = string.IsNullOrWhiteSpace(m.Name) ? m.Id : m.Name;
            var content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = name, FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = Brush("#F4F4F5"), TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = m.Id, FontFamily = (FontFamily)this.FindResource("Mono")!, FontSize = 9, Foreground = Brush("#77757F"), Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis },
                },
            };
            var rb = new RadioButton { Classes = { "card" }, GroupName = "models", Content = content, Tag = m.Id };
            ToolTip.SetTip(rb, m.Id);
            AutomationPropertiesName(rb, name);
            rb.IsCheckedChanged += (s, _) =>
            {
                var r = (RadioButton)s!;
                if (r.IsChecked != true) return;
                if (!sync) { sync = true; ModelBox.Text = (string)r.Tag!; sync = false; }
                UpdateCmd();
            };
            ModelGrid.Children.Add(rb);
        }
    }

    static void AutomationPropertiesName(Control c, string name) => Avalonia.Automation.AutomationProperties.SetName(c, name);

    void BuildRecents()
    {
        Recents.Children.Clear();
        foreach (string r in cfg.Recent.Where(File.Exists).Take(6))
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new Path { Classes = { "ic" }, Data = (Geometry)this.FindResource("IcClock")!, Width = 11, Height = 11, Stroke = Brush("#77757F") });
            sp.Children.Add(new TextBlock
            {
                Text = System.IO.Path.GetFileName(r), Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, MaxWidth = 220, TextTrimming = TextTrimming.CharacterEllipsis,
            });
            var b = new Button { Classes = { "ghost", "chip" }, Content = sp, Tag = r };
            ToolTip.SetTip(b, r);
            AutomationPropertiesName(b, "Usar " + System.IO.Path.GetFileName(r));
            b.Click += (s, _) =>
            {
                string p = (string)((Button)s!).Tag!;
                SetFile(p);
                ShowToast("Usando " + System.IO.Path.GetFileName(p), false);
            };
            Recents.Children.Add(b);
        }
        Recents.IsVisible = Recents.Children.Count > 0;
    }

    void SetFile(string p) { filePath = p; UpdateFile(); }

    void UpdateFile()
    {
        if (FileOk())
        {
            var fi = new System.IO.FileInfo(filePath);
            string[] lines;
            try { lines = File.ReadAllLines(filePath); } catch (Exception) { lines = []; }
            string kb = (fi.Length / 1024.0).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
            FileName.Text = fi.Name;
            FileInfo.Text = $"{lines.Length} linhas  ·  {kb} KB  ·  {fi.DirectoryName}";
            FileInfo.Foreground = Brush("#8B8A94");
            FileIcon.Stroke = Brushes.White;
            FileIconBox.Background = Brush("#DD6E4A");
            BtnEdit.IsVisible = true;

            var prev = lines.Where(l => l.Trim().Length > 0).Take(3)
                            .Select(l => { string t = l.TrimEnd(); return t.Length > 110 ? t[..110] + "…" : t; });
            string txt = string.Join("\n", prev);
            PreviewText.Text = txt.Length > 0 ? txt : "(arquivo vazio)";
            PreviewBox.IsVisible = !compact;
        }
        else
        {
            FileIcon.Stroke = Brush("#8B8A94");
            FileIconBox.Background = Brush("#221F27");
            PreviewBox.IsVisible = false;
            BtnEdit.IsVisible = false;
            FileName.Text = "Solte um arquivo aqui";
            if (!string.IsNullOrEmpty(filePath))
            {
                FileInfo.Text = "Não encontrado: " + filePath;
                FileInfo.Foreground = Brush("#F87171");
            }
            else
            {
                FileInfo.Text = "ou clique para procurar  ·  .txt, .md";
                FileInfo.Foreground = Brush("#8B8A94");
            }
        }
        UpdateCmd();
    }

    void UpdateModeHint() => ModeHint.Text = cfg.Mode == "append"
        ? "Seu arquivo entra no final do prompt padrão do Claude Code, que continua com as instruções de ferramentas."
        : "Seu arquivo substitui todo o prompt padrão do Claude Code (--system-prompt-file).";

    void UpdateCmd() => CmdText.Text = string.Join("\n", Launch.CommandLines(Request(), os));

    void ShowToast(string msg, bool isError)
    {
        ToastText.Text = msg;
        Toast.Background = Brush(isError ? "#3B1820" : "#1E2B25");
        Toast.BorderBrush = Brush(isError ? "#7A2E3E" : "#2F5A45");
        ToastText.Foreground = Brush(isError ? "#FCA5A5" : "#86EFAC");
        Toast.Opacity = 1;
        toastTimer?.Dispose();
        toastTimer = DispatcherTimer.RunOnce(() => Toast.Opacity = 0, TimeSpan.FromSeconds(isError ? 3.5 : 2));
    }

    async Task BrowseAsync()
    {
        try
        {
            string? d = string.IsNullOrEmpty(filePath) ? null : System.IO.Path.GetDirectoryName(filePath);
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Escolha o arquivo de system prompt",
                AllowMultiple = false,
                SuggestedStartLocation = d != null ? await StorageProvider.TryGetFolderFromPathAsync(d) : null,
                FileTypeFilter =
                [
                    new FilePickerFileType("Texto / Markdown")
                    {
                        Patterns = ["*.txt", "*.md"],
                        AppleUniformTypeIdentifiers = ["public.plain-text", "net.daringfireball.markdown"],
                        MimeTypes = ["text/plain", "text/markdown"],
                    },
                    FilePickerFileTypes.All,
                ],
            });
            if (files.FirstOrDefault()?.TryGetLocalPath() is { } p) { SetFile(p); ShowToast("Arquivo carregado", false); }
        }
        catch (Exception ex) { ShowToast("Erro ao abrir seletor: " + ex.Message, true); }
    }

    // ---------------------------------------------------------- launch claude

    async Task LaunchAsync()
    {
        string model = Model(), dir = Dir();
        if (!FileOk()) { ShowToast("Escolha um arquivo de system prompt", true); return; }
        if (model.Length == 0) { ShowToast("Escolha um modelo", true); return; }
        if (!Directory.Exists(dir)) { ShowToast("A pasta de trabalho não existe", true); return; }

        var req = Request();
        string? error;
        try { error = await Task.Run(() => Launch.Start(req, claudePath, cfg.Terminal)); }
        catch (Exception ex) { error = "Falha ao abrir o terminal: " + ex.Message; }
        if (error != null) { ShowToast(error, true); return; }

        cfg.Recent.RemoveAll(r => string.Equals(r, filePath, PathCmp));
        cfg.Recent.Insert(0, filePath);
        if (cfg.Recent.Count > 10) cfg.Recent.RemoveRange(10, cfg.Recent.Count - 10);
        cfg.PromptFile = filePath;
        cfg.Model = model;
        cfg.WorkDir = dir;
        try { cfg.Save(); }
        catch (Exception) { /* Claude already started; a read-only config only loses the remembered choices. */ }
        Close();
    }
}
