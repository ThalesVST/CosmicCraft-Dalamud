using System;
using System.Linq;

namespace SamplePlugin;

// Executa a rotacao como uma macro do jogo: envia a linha, espera o <wait.N> e segue.
// Nao depende do chat nem confirma o efeito de cada habilidade.
public sealed class MacroRunner
{
    // Janela para repetir uma linha que o jogo ainda nao aceita (animacao ou lag).
    private const double RetrySeconds = 2.5;
    private const double StartDelaySeconds = 1.0;

    private readonly Func<string, bool> send;
    private (string Action, int Wait)[] lines = Array.Empty<(string, int)>();
    private DateTime nextAt;
    private DateTime? firstAttemptAt;

    public MacroRunner(Func<string, bool> send) => this.send = send;

    public bool Running { get; private set; }
    public bool Paused { get; private set; }
    public int Line { get; private set; }
    public int Total => lines.Length;
    public int Skipped { get; private set; }
    public string Status { get; private set; } = "Parado.";
    public string CurrentAction => Line < lines.Length ? lines[Line].Action : "";

    public bool Start(string[] actions)
    {
        if (Running || actions is null || actions.Length == 0) return false;
        // Mesma validacao da macro de texto: com habilidade desconhecida, nada e enviado.
        var generated = RaphaelMacroFormatter.Build(actions);
        if (!generated.Success)
        {
            Status = generated.Error;
            return false;
        }
        lines = actions.Select(a => (a, RaphaelMacroFormatter.WaitFor(a))).ToArray();
        Line = 0;
        Skipped = 0;
        Paused = false;
        Running = true;
        firstAttemptAt = null;
        nextAt = DateTime.UtcNow.AddSeconds(StartDelaySeconds);
        Status = "Executando.";
        return true;
    }

    public void TogglePause()
    {
        if (!Running) return;
        Paused = !Paused;
        firstAttemptAt = null;
        Status = Paused ? "Pausado." : "Executando.";
    }

    public void Stop(string reason)
    {
        if (!Running) return;
        Running = false;
        Paused = false;
        Status = reason;
    }

    public void Update()
    {
        var now = DateTime.UtcNow;
        if (!Running || Paused || now < nextAt) return;
        // So encerra depois da espera da ultima linha.
        if (Line >= lines.Length)
        {
            Stop(Skipped == 0 ? "Macro concluida." : $"Macro concluida; {Skipped} linha(s) recusada(s) pelo jogo.");
            return;
        }
        firstAttemptAt ??= now;
        var (action, wait) = lines[Line];
        if (!send(action))
        {
            if ((now - firstAttemptAt.Value).TotalSeconds < RetrySeconds)
            {
                nextAt = now.AddMilliseconds(100);
                return;
            }
            Skipped++; // como na macro nativa, a linha recusada nao interrompe as demais
        }
        Line++;
        firstAttemptAt = null;
        nextAt = now.AddSeconds(wait);
    }
}
