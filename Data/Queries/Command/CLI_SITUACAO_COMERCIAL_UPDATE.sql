UPDATE TBT_CLIENTE
SET CodSituacaoCliente = @CodSituacaoCliente,
    CreditoLiberado = @CreditoLiberado,
    IndAtivo = @IndAtivo,
    CodClasseRisco = @CodClasseRisco,
    UsaClasseRisco = @UsaClasseRisco,
    UltimaAtualizacao = @UltimaAtualizacao
WHERE CodPessoaCliente = @CodPessoaCliente;
