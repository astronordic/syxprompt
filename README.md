# SyxPrompt

Painel para abrir o **Claude Code** com o **seu system prompt**, no **modelo que você escolher** e sempre em **bypass permissions**, sem digitar nada no terminal.

O painel faz o mesmo que este comando, só que com alguns cliques:

```powershell
claude --system-prompt-file "C:\caminho\prompt.txt" --model claude-opus-5-5 --dangerously-skip-permissions
```

- **Um único arquivo:** `SyxPrompt.exe` tem cerca de 100 KB e não precisa de instalação nem de runtime extra. Usa o .NET Framework 4.8, que já vem no Windows 10 e 11.
- **Se adapta a qualquer tela:** respeita a área útil do monitor, tem suporte a DPI por monitor e pode ser redimensionada. Em janelas estreitas os cards de modelo passam para 2 colunas, e em janelas baixas entra o modo compacto com rolagem. O botão **Abrir Claude** fica sempre visível.
- **Arraste e solte** o arquivo de prompt na janela, ou clique para procurar. O painel mostra uma prévia das primeiras linhas, o número de linhas e o tamanho.
- **Arquivos recentes** aparecem como atalhos de um clique.
- **Cards de modelo** (Opus, Sonnet, Haiku, Fable), mais um campo para digitar qualquer ID de modelo.
- **Modo do prompt:**
  - **Substituir o padrão** (`--system-prompt-file`): o seu arquivo vira o system prompt inteiro.
  - **Adicionar ao padrão** (`--append-system-prompt-file`): mantém o prompt original do Claude Code, com as instruções de ferramentas, e acrescenta o seu no final.
- **Pasta de trabalho:** escolha em qual pasta o Claude vai rodar.
- **Prévia do comando**, com botão para copiar.
- Abre no **Windows Terminal** se ele estiver instalado. Se não, abre no PowerShell.
- Lembra a última escolha de arquivo, modelo, pasta e modo.

## Requisitos

- Windows 10 ou 11
- [Claude Code](https://claude.com/claude-code) instalado, com o comando `claude` disponível

## Uso

1. Baixe o `SyxPrompt.exe` da página de releases e abra.
2. Arraste o arquivo de system prompt (`.txt` / `.md`) para a janela.
3. Escolha o modelo, o modo e a pasta.
4. Clique em **Abrir Claude** ou aperte **Enter**.

| Atalho   | Ação                    |
|----------|-------------------------|
| `Enter`  | Abrir o Claude          |
| `Ctrl+O` | Procurar arquivo        |
| `Esc`    | Fechar                  |

Também dá para passar o arquivo direto: arraste um `.txt` em cima do `SyxPrompt.exe`, use "Abrir com" ou rode:

```powershell
SyxPrompt.exe "C:\prompts\meu-prompt.txt"
```

> **Atenção:** `--dangerously-skip-permissions` faz o Claude executar comandos e editar arquivos **sem pedir confirmação**. Use só em pastas e máquinas em que você confia.

## Configuração

As preferências ficam em `%APPDATA%\SyxPrompt\config.json`.

**Modo portátil:** se existir um arquivo `syxprompt.config.json` na mesma pasta do `.exe`, o painel usa esse arquivo. Isso é útil para levar o programa num pendrive.

```json
{
  "PromptFile": "C:\\prompts\\meu-prompt.txt",
  "Model": "claude-opus-5-5",
  "WorkDir": "C:\\Users\\voce\\projetos",
  "Mode": "replace",
  "Terminal": "auto",
  "Recent": [],
  "Models": [
    { "Name": "Opus 5.5",   "Id": "claude-opus-5-5" },
    { "Name": "Sonnet 5.5", "Id": "claude-sonnet-5-5" },
    { "Name": "Haiku 5.5",  "Id": "claude-haiku-5-5" },
    { "Name": "Fable 5.2",  "Id": "claude-fable-5-2" }
  ]
}
```

| Campo      | Valores                                   |
|------------|-------------------------------------------|
| `Mode`     | `replace` ou `append`                     |
| `Terminal` | `auto`, `wt`, `powershell` ou `pwsh`      |
| `Models`   | lista de cards de modelo; edite à vontade |

## Compilar do código-fonte

Não precisa de Visual Studio nem do .NET SDK: o `build.ps1` usa o compilador C# que já vem no Windows.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1        # gera dist\SyxPrompt.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Run   # gera e abre
```

```
syxprompt/
├─ src/
│  ├─ SyxPrompt.cs        # lógica do app (C# 5, .NET Framework 4.8, WPF)
│  ├─ MainWindow.xaml     # interface (embutida no .exe)
│  └─ app.manifest        # DPI por monitor, Windows 10/11
├─ assets/icon.ico        # gerado pelo build se não existir
├─ build.ps1
└─ dist/SyxPrompt.exe     # saída
```

## Perguntas frequentes

**O Windows mostra "O Windows protegeu o computador" (SmartScreen).**
O `.exe` não tem assinatura digital. Clique em *Mais informações* → *Executar assim mesmo*, ou compile você mesmo a partir do código-fonte.

**Aparece "Claude Code não encontrado".**
O painel procura `claude.exe` / `claude.cmd` no `PATH`, em `%USERPROFILE%\.local\bin` e em `%APPDATA%\npm`. Instale o Claude Code ou adicione-o ao `PATH`.

## Licença

[MIT](LICENSE)
