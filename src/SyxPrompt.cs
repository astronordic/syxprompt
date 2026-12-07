// SyxPrompt - launcher para o Claude Code com system prompt de arquivo, escolha de modelo e bypass permissions.
// Compila com o csc.exe do .NET Framework 4.x que vem no Windows (C# 5). Veja build.ps1.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

[assembly: AssemblyTitle("SyxPrompt")]
[assembly: AssemblyProduct("SyxPrompt")]
[assembly: AssemblyDescription("Launcher para Claude Code com system prompt customizado")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace SyxPrompt
{
    // ------------------------------------------------------------------ config

    public class ModelInfo
    {
        public string Name { get; set; }
        public string Id { get; set; }
    }

    public class Config
    {
        public string PromptFile { get; set; }
        public string Model { get; set; }
        public string WorkDir { get; set; }
        public string Mode { get; set; }       // "replace" | "append"
        public string Terminal { get; set; }   // "auto" | "wt" | "powershell" | "pwsh"
        public List<string> Recent { get; set; }
        public List<ModelInfo> Models { get; set; }

        [ScriptIgnore] public string FilePath { get; set; }

        public static Config Load()
        {
            string exeDir = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string portable = System.IO.Path.Combine(exeDir, "syxprompt.config.json");
            string path = File.Exists(portable)
                ? portable
                : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SyxPrompt", "config.json");

            Config c = null;
            try
            {
                if (File.Exists(path))
                    c = new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch { }
            if (c == null) c = new Config();
            c.FilePath = path;

            if (c.PromptFile == null) c.PromptFile = "";
            if (string.IsNullOrWhiteSpace(c.Model)) c.Model = "claude-opus-5-5";
            if (string.IsNullOrWhiteSpace(c.WorkDir)) c.WorkDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (c.Mode != "append") c.Mode = "replace";
            if (string.IsNullOrWhiteSpace(c.Terminal)) c.Terminal = "auto";
            if (c.Recent == null) c.Recent = new List<string>();
            if (c.Models == null || c.Models.Count == 0)
            {
                c.Models = new List<ModelInfo>
                {
                    new ModelInfo { Name = "Opus 5.5",   Id = "claude-opus-5-5" },
                    new ModelInfo { Name = "Sonnet 5.5", Id = "claude-sonnet-5-5" },
                    new ModelInfo { Name = "Haiku 5.5",  Id = "claude-haiku-5-5" },
                    new ModelInfo { Name = "Fable 5.2",  Id = "claude-fable-5-2" }
                };
            }
            return c;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath));
                string json = PrettyJson(new JavaScriptSerializer().Serialize(this));
                File.WriteAllText(FilePath, json, new UTF8Encoding(false));
            }
            catch { }
        }

        static string PrettyJson(string json)
        {
            var sb = new StringBuilder();
            int ind = 0; bool inStr = false;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (inStr)
                {
                    sb.Append(ch);
                    if (ch == '\\' && i + 1 < json.Length) sb.Append(json[++i]);
                    else if (ch == '"') inStr = false;
                    continue;
                }
                switch (ch)
                {
                    case '"': inStr = true; sb.Append(ch); break;
                    case '{':
                    case '[':
                        if (i + 1 < json.Length && (json[i + 1] == '}' || json[i + 1] == ']')) { sb.Append(ch).Append(json[++i]); break; }
                        ind++; sb.Append(ch).Append('\n').Append(' ', ind * 2); break;
                    case '}':
                    case ']':
                        ind--; sb.Append('\n').Append(' ', ind * 2).Append(ch); break;
                    case ',': sb.Append(",\n").Append(' ', ind * 2); break;
                    case ':': sb.Append(": "); break;
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------------ seletor de pasta moderno (IFileOpenDialog)

    static class FolderPicker
    {
        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        class FileOpenDialogCoClass { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint c, IntPtr spec);
            void SetFileTypeIndex(uint i);
            void GetFileTypeIndex(out uint i);
            void Advise(IntPtr sink, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem si);
            void SetFolder(IShellItem si);
            void GetFolder(out IShellItem si);
            void GetCurrentSelection(out IShellItem si);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem si);
            void AddPlace(IShellItem si, int fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string ext);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr filter);
            void GetResults(out IntPtr items);
            void GetSelectedItems(out IntPtr items);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem si);
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes(uint mask, out uint attribs);
            void Compare(IShellItem si, uint hint, out int order);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc,
            [In, MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

        public static string Pick(Window owner, string initial)
        {
            var dlg = (IFileOpenDialog)new FileOpenDialogCoClass();
            dlg.SetOptions(0x20 | 0x40); // FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM
            dlg.SetTitle("Escolha a pasta de trabalho");
            if (!string.IsNullOrEmpty(initial) && Directory.Exists(initial))
            {
                try
                {
                    IShellItem si;
                    SHCreateItemFromParsingName(initial, IntPtr.Zero, typeof(IShellItem).GUID, out si);
                    dlg.SetFolder(si);
                }
                catch { }
            }
            if (dlg.Show(new WindowInteropHelper(owner).Handle) != 0) return null;
            IShellItem result;
            dlg.GetResult(out result);
            string path;
            result.GetDisplayName(0x80058000, out path); // SIGDN_FILESYSPATH
            return path;
        }
    }

    // ------------------------------------------------------------------ janela

    public class MainUI
    {
        readonly Window win;
        readonly Config cfg;
        string filePath;
        string claudePath;
        bool sync, compact;

        Border Root, FileIconBox, PreviewBox, Toast, Warn;
        Grid TitleBar, Drop;
        Rectangle DropDash;
        TextBlock Subtitle, FileIcon, FileName, FileInfo, PreviewText, ModeHint, CmdText, ToastText,
                  WarnText, BrowseLabel, DirLabel, FooterHint, ModelHint, BypassLabel;
        Button BtnMin, BtnClose, BtnEdit, BtnBrowse, BtnDir, BtnCopy, BtnLaunch;
        WrapPanel Recents;
        UniformGrid ModelGrid;
        TextBox ModelBox, DirBox;
        RadioButton ModeReplace, ModeAppend;

        public Window Window { get { return win; } }

        public MainUI(string[] args)
        {
            cfg = Config.Load();

            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SyxPrompt.MainWindow.xaml"))
                win = (Window)XamlReader.Load(s);

            Bind();
            SizeToScreen();
            Wire();

            claudePath = FindClaude();
            if (claudePath == null)
            {
                Warn.Visibility = Visibility.Visible;
                WarnText.Text = "Claude Code não encontrado no PATH. Instale em claude.com/claude-code. O painel vai tentar rodar \"claude\" mesmo assim.";
            }

            // estado inicial
            filePath = cfg.PromptFile;
            if (args != null && args.Length > 0 && File.Exists(args[0])) filePath = System.IO.Path.GetFullPath(args[0]);
            DirBox.Text = cfg.WorkDir;
            BuildModelCards();
            ModelBox.Text = cfg.Model;
            if (cfg.Mode == "append") ModeAppend.IsChecked = true; else ModeReplace.IsChecked = true;
            UpdateModeHint();
            BuildRecents();
            UpdateFile();
        }

        T E<T>(string name) where T : class { return win.FindName(name) as T; }

        void Bind()
        {
            Root = E<Border>("Root"); FileIconBox = E<Border>("FileIconBox"); PreviewBox = E<Border>("PreviewBox");
            Toast = E<Border>("Toast"); Warn = E<Border>("Warn");
            TitleBar = E<Grid>("TitleBar"); Drop = E<Grid>("Drop"); DropDash = E<Rectangle>("DropDash");
            Subtitle = E<TextBlock>("Subtitle"); FileIcon = E<TextBlock>("FileIcon"); FileName = E<TextBlock>("FileName");
            FileInfo = E<TextBlock>("FileInfo"); PreviewText = E<TextBlock>("PreviewText"); ModeHint = E<TextBlock>("ModeHint");
            CmdText = E<TextBlock>("CmdText"); ToastText = E<TextBlock>("ToastText"); WarnText = E<TextBlock>("WarnText");
            BrowseLabel = E<TextBlock>("BrowseLabel"); DirLabel = E<TextBlock>("DirLabel"); FooterHint = E<TextBlock>("FooterHint");
            ModelHint = E<TextBlock>("ModelHint"); BypassLabel = E<TextBlock>("BypassLabel");
            BtnMin = E<Button>("BtnMin"); BtnClose = E<Button>("BtnClose"); BtnEdit = E<Button>("BtnEdit");
            BtnBrowse = E<Button>("BtnBrowse"); BtnDir = E<Button>("BtnDir"); BtnCopy = E<Button>("BtnCopy"); BtnLaunch = E<Button>("BtnLaunch");
            Recents = E<WrapPanel>("Recents"); ModelGrid = E<UniformGrid>("ModelGrid");
            ModelBox = E<TextBox>("ModelBox"); DirBox = E<TextBox>("DirBox");
            ModeReplace = E<RadioButton>("ModeReplace"); ModeAppend = E<RadioButton>("ModeAppend");
        }

        // ---------------------------------------------------------- layout adaptável

        void SizeToScreen()
        {
            Rect wa = SystemParameters.WorkArea;
            win.MaxHeight = wa.Height;
            win.MaxWidth = wa.Width;
            win.Width = Math.Min(640, wa.Width);
            win.MinWidth = Math.Min(win.MinWidth, wa.Width);
            win.MinHeight = Math.Min(win.MinHeight, wa.Height);
        }

        void ApplyResponsive()
        {
            double w = win.ActualWidth - 36, h = win.ActualHeight - 36;
            if (w <= 0 || h <= 0) return;

            ModelGrid.Columns = w < 540 ? 2 : 4;
            Subtitle.Visibility = w < 450 ? Visibility.Collapsed : Visibility.Visible;
            BrowseLabel.Visibility = w < 500 ? Visibility.Collapsed : Visibility.Visible;
            DirLabel.Visibility = w < 500 ? Visibility.Collapsed : Visibility.Visible;
            ModelHint.Visibility = w < 520 ? Visibility.Collapsed : Visibility.Visible;
            BypassLabel.Text = w < 480 ? "Bypass ativo" : "Bypass permissions sempre ativo";

            bool c = h < (compact ? 820 : 760); // histerese para não piscar
            if (c != compact)
            {
                compact = c;
                ModeHint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                FooterHint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                UpdateFile();
            }

            // garante que a janela continue dentro da tela
            Rect wa = SystemParameters.WorkArea;
            if (win.Top + win.ActualHeight > wa.Bottom) win.Top = Math.Max(wa.Top, wa.Bottom - win.ActualHeight);
            if (win.Left + win.ActualWidth > wa.Right) win.Left = Math.Max(wa.Left, wa.Right - win.ActualWidth);
        }

        // ---------------------------------------------------------- eventos

        void Wire()
        {
            win.SizeChanged += delegate { ApplyResponsive(); };
            win.Loaded += delegate { ApplyResponsive(); };

            TitleBar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 1) try { win.DragMove(); } catch { }
            };
            BtnClose.Click += delegate { CloseAnimated(); };
            BtnMin.Click += delegate { win.WindowState = WindowState.Minimized; };

            win.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { CloseAnimated(); e.Handled = true; }
                else if (e.Key == Key.Enter) { Launch(); e.Handled = true; }
                else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control) { Browse(); e.Handled = true; }
            };

            BtnBrowse.Click += delegate { Browse(); };
            Drop.MouseLeftButtonUp += delegate { Browse(); };
            Drop.MouseEnter += delegate
            {
                if (FileOk()) DropDash.Stroke = B("#4A4653"); else SetDropHot(true);
            };
            Drop.MouseLeave += delegate { SetDropHot(false); };
            BtnEdit.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true, Verb = "edit" }); }
                catch { try { Process.Start("notepad.exe", Arg(filePath)); } catch { } }
            };

            win.DragOver += delegate(object s, DragEventArgs e)
            {
                bool ok = e.Data.GetDataPresent(DataFormats.FileDrop);
                e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
                if (ok) SetDropHot(true);
                e.Handled = true;
            };
            win.DragLeave += delegate { SetDropHot(false); };
            win.Drop += delegate(object s, DragEventArgs e)
            {
                SetDropHot(false);
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null || files.Length == 0) return;
                if (File.Exists(files[0])) { SetFile(files[0]); ShowToast("Arquivo carregado", false); }
                else ShowToast("Solte um arquivo, não uma pasta", true);
            };

            ModelBox.TextChanged += delegate
            {
                if (sync) return;
                sync = true;
                string t = ModelBox.Text.Trim();
                foreach (RadioButton rb in ModelGrid.Children) rb.IsChecked = (string)rb.Tag == t;
                sync = false;
                UpdateCmd();
            };

            ModeReplace.Checked += delegate { cfg.Mode = "replace"; UpdateModeHint(); UpdateCmd(); };
            ModeAppend.Checked += delegate { cfg.Mode = "append"; UpdateModeHint(); UpdateCmd(); };

            DirBox.TextChanged += delegate { UpdateCmd(); };
            BtnDir.Click += delegate
            {
                try
                {
                    string p = FolderPicker.Pick(win, DirBox.Text.Trim());
                    if (p != null) DirBox.Text = p;
                }
                catch (Exception ex) { ShowToast("Erro ao abrir seletor: " + ex.Message, true); }
            };

            BtnCopy.Click += delegate
            {
                try
                {
                    Clipboard.SetText("Set-Location -LiteralPath " + Q(DirBox.Text.Trim()) + "; claude " + ClaudeArgs());
                    ShowToast("Comando copiado", false);
                }
                catch { ShowToast("Não foi possível copiar", true); }
            };

            BtnLaunch.Click += delegate { Launch(); };
        }

        // ---------------------------------------------------------- UI helpers

        static readonly BrushConverter bc = new BrushConverter();
        static Brush B(string hex) { return (Brush)bc.ConvertFromString(hex); }
        static string Q(string s) { return "'" + (s ?? "").Replace("'", "''") + "'"; }
        static string Arg(string s) { return "\"" + (s.EndsWith("\\") ? s + "\\" : s) + "\""; }

        bool FileOk() { return !string.IsNullOrEmpty(filePath) && File.Exists(filePath); }

        void SetDropHot(bool hot)
        {
            DropDash.Stroke = B(hot ? "#E07A5F" : "#38353F");
            DropDash.Fill = B(hot ? "#1F1613" : "#121116");
        }

        void BuildModelCards()
        {
            ModelGrid.Children.Clear();
            foreach (var m in cfg.Models)
            {
                if (m == null || string.IsNullOrWhiteSpace(m.Id)) continue;
                var rb = new RadioButton
                {
                    Style = (Style)win.FindResource("ModelCard"),
                    GroupName = "models",
                    Content = string.IsNullOrWhiteSpace(m.Name) ? m.Id : m.Name,
                    Tag = m.Id,
                    ToolTip = m.Id
                };
                rb.Checked += delegate(object s, RoutedEventArgs e)
                {
                    if (!sync) { sync = true; ModelBox.Text = (string)((RadioButton)s).Tag; sync = false; }
                    UpdateCmd();
                };
                ModelGrid.Children.Add(rb);
            }
        }

        void BuildRecents()
        {
            Recents.Children.Clear();
            foreach (string r in cfg.Recent.Where(x => !string.IsNullOrEmpty(x) && File.Exists(x)).Take(6))
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                sp.Children.Add(new TextBlock
                {
                    Text = "", FontFamily = (FontFamily)win.FindResource("Icons"), FontSize = 10,
                    VerticalAlignment = VerticalAlignment.Center, Foreground = B("#77757F")
                });
                sp.Children.Add(new TextBlock
                {
                    Text = System.IO.Path.GetFileName(r), Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center, MaxWidth = 220, TextTrimming = TextTrimming.CharacterEllipsis
                });
                var b = new Button { Style = (Style)win.FindResource("Chip"), Content = sp, Tag = r, ToolTip = r };
                b.Click += delegate(object s, RoutedEventArgs e)
                {
                    string p = (string)((Button)s).Tag;
                    SetFile(p);
                    ShowToast("Usando " + System.IO.Path.GetFileName(p), false);
                };
                Recents.Children.Add(b);
            }
            Recents.Visibility = Recents.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void SetFile(string p) { filePath = p; UpdateFile(); }

        void UpdateFile()
        {
            if (FileOk())
            {
                var fi = new System.IO.FileInfo(filePath);
                string[] lines;
                try { lines = File.ReadAllLines(filePath); } catch { lines = new string[0]; }
                FileName.Text = fi.Name;
                FileInfo.Text = lines.Length + " linhas  ·  " + Math.Round(fi.Length / 1024.0, 1) + " KB  ·  " + fi.DirectoryName;
                FileInfo.Foreground = B("#8B8A94");
                FileIcon.Foreground = Brushes.White;
                FileIconBox.Background = B("#DD6E4A");
                BtnEdit.Visibility = Visibility.Visible;

                var prev = lines.Where(l => l.Trim().Length > 0).Take(3)
                                .Select(l => { string t = l.TrimEnd(); return t.Length > 110 ? t.Substring(0, 110) + "…" : t; });
                string txt = string.Join("\n", prev);
                PreviewText.Text = txt.Length > 0 ? txt : "(arquivo vazio)";
                PreviewBox.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            }
            else
            {
                FileIcon.Foreground = B("#8B8A94");
                FileIconBox.Background = B("#221F27");
                PreviewBox.Visibility = Visibility.Collapsed;
                BtnEdit.Visibility = Visibility.Collapsed;
                FileName.Text = "Solte um arquivo aqui";
                if (!string.IsNullOrEmpty(filePath))
                {
                    FileInfo.Text = "Não encontrado: " + filePath;
                    FileInfo.Foreground = B("#F87171");
                }
                else
                {
                    FileInfo.Text = "ou clique para procurar  ·  .txt, .md";
                    FileInfo.Foreground = B("#8B8A94");
                }
            }
            UpdateCmd();
        }

        void UpdateModeHint()
        {
            ModeHint.Text = cfg.Mode == "append"
                ? "Seu arquivo entra no final do prompt padrão do Claude Code, que continua com as instruções de ferramentas."
                : "Seu arquivo substitui todo o prompt padrão do Claude Code (--system-prompt-file).";
        }

        string ClaudeArgs()
        {
            string flag = cfg.Mode == "append" ? "--append-system-prompt-file" : "--system-prompt-file";
            return flag + " " + Q(filePath) + " --model " + Q(ModelBox.Text.Trim()) + " --dangerously-skip-permissions";
        }

        void UpdateCmd()
        {
            if (CmdText == null || ModelBox == null || DirBox == null) return;
            CmdText.Text = "cd " + Q(DirBox.Text.Trim()) + "\nclaude " + ClaudeArgs();
        }

        void ShowToast(string msg, bool isError)
        {
            ToastText.Text = msg;
            Toast.Background = B(isError ? "#3B1820" : "#1E2B25");
            Toast.BorderBrush = B(isError ? "#7A2E3E" : "#2F5A45");
            ToastText.Foreground = B(isError ? "#FCA5A5" : "#86EFAC");

            var a = new DoubleAnimationUsingKeyFrames();
            double[][] k = { new[] { 0.0, 0.0 }, new[] { 1.0, 0.18 }, new[] { 1.0, 2.0 }, new[] { 0.0, 2.4 } };
            foreach (var kv in k)
                a.KeyFrames.Add(new EasingDoubleKeyFrame(kv[0], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(kv[1]))));
            Toast.BeginAnimation(UIElement.OpacityProperty, a);

            var move = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var tt = new TranslateTransform();
            Toast.RenderTransform = tt;
            tt.BeginAnimation(TranslateTransform.YProperty, move);
        }

        void CloseAnimated()
        {
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(170));
            a.Completed += delegate { win.Close(); };
            Root.BeginAnimation(UIElement.OpacityProperty, a);
        }

        void Browse()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Escolha o arquivo de system prompt",
                Filter = "Texto / Markdown (*.txt;*.md)|*.txt;*.md|Todos os arquivos (*.*)|*.*"
            };
            try
            {
                string d = string.IsNullOrEmpty(filePath) ? null : System.IO.Path.GetDirectoryName(filePath);
                if (d != null && Directory.Exists(d)) dlg.InitialDirectory = d;
            }
            catch { }
            if (dlg.ShowDialog(win) == true) { SetFile(dlg.FileName); ShowToast("Arquivo carregado", false); }
        }

        // ---------------------------------------------------------- abrir o Claude

        static string FindClaude()
        {
            var dirs = new List<string>((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'));
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            dirs.Add(System.IO.Path.Combine(home, ".local", "bin"));
            dirs.Add(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"));
            foreach (string d in dirs)
            {
                if (string.IsNullOrWhiteSpace(d)) continue;
                foreach (string name in new[] { "claude.exe", "claude.cmd" })
                {
                    try
                    {
                        string p = System.IO.Path.Combine(d.Trim().Trim('"'), name);
                        if (File.Exists(p)) return p;
                    }
                    catch { }
                }
            }
            return null;
        }

        static string WindowsTerminal()
        {
            string p = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "wt.exe");
            return File.Exists(p) ? p : null;
        }

        void Launch()
        {
            string model = ModelBox.Text.Trim();
            string dir = DirBox.Text.Trim();

            if (!FileOk()) { ShowToast("Escolha um arquivo de system prompt", true); return; }
            if (model.Length == 0) { ShowToast("Escolha um modelo", true); return; }
            if (!Directory.Exists(dir)) { ShowToast("A pasta de trabalho não existe", true); return; }

            cfg.Recent.RemoveAll(r => string.Equals(r, filePath, StringComparison.OrdinalIgnoreCase));
            cfg.Recent.Insert(0, filePath);
            if (cfg.Recent.Count > 10) cfg.Recent.RemoveRange(10, cfg.Recent.Count - 10);
            cfg.PromptFile = filePath;
            cfg.Model = model;
            cfg.WorkDir = dir;
            cfg.Save();

            string title = "Claude · " + model + " · " + System.IO.Path.GetFileName(filePath);
            string exe = claudePath != null ? "& " + Q(claudePath) : "claude";
            string script =
                "$Host.UI.RawUI.WindowTitle = " + Q(title) + "\n" +
                "Set-Location -LiteralPath " + Q(dir) + "\n" +
                exe + " " + ClaudeArgs();
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

            string term = (cfg.Terminal ?? "auto").ToLowerInvariant();
            string shell = term == "pwsh" ? "pwsh.exe" : "powershell.exe";
            string shellArgs = "-NoExit -NoLogo -ExecutionPolicy Bypass -EncodedCommand " + enc;
            string wt = WindowsTerminal();

            try
            {
                if ((term == "auto" || term == "wt") && wt != null)
                    Process.Start(new ProcessStartInfo(wt, "-d " + Arg(dir) + " " + shell + " " + shellArgs) { UseShellExecute = true });
                else
                    Process.Start(new ProcessStartInfo(shell, shellArgs) { WorkingDirectory = dir, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowToast("Falha ao abrir o terminal: " + ex.Message, true);
                return;
            }
            CloseAnimated();
        }
    }

    // ------------------------------------------------------------------ entrada

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.ToString(), "SyxPrompt - erro", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            var ui = new MainUI(args);
            app.Run(ui.Window);
        }
    }
}
