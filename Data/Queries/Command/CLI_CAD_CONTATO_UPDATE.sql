UPDATE TBT_CONTATO
SET Nome = @Nome, Cargo = @Cargo, Email = @Email, DataNascimento = @DataNascimento, Telefone = @Telefone, CopiaPedido = @CopiaPedido,
    CopiaBoleto = @CopiaBoleto, IndEditado = 1, AlertaPagamento = @AlertaPagamento, AlertaVencimento = @AlertaVencimento,
    RecebeMarketing = @RecebeMarketing, CtrlDataOperacao = @CtrlDataOperacao
WHERE CodPessoaCliente = @CodPessoaCliente AND SeqContato = @SeqContato;
