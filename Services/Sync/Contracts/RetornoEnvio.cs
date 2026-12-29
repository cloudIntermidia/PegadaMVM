namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>Resposta do servico de envio, UPLOADURL (WcfModelResult do PegadaMV).</summary>
public record RetornoEnvio(bool Sucesso, string? CodMensagem, string? Codigo, string? Excecao, string? Situacao = null);
