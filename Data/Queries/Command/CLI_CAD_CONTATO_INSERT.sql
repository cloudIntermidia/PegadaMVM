INSERT INTO TBT_CONTATO
	(CodPessoaCliente, SeqContato, Nome, Cargo, Email, DataNascimento, Telefone, CopiaPedido, CopiaBoleto,
	 IndExcluido, IndEditado, AlertaPagamento, AlertaVencimento, RecebeMarketing, CtrlDataOperacao)
VALUES
	(@CodPessoaCliente, @SeqContato, @Nome, @Cargo, @Email, @DataNascimento, @Telefone, @CopiaPedido, @CopiaBoleto,
	 0, 1, @AlertaPagamento, @AlertaVencimento, @RecebeMarketing, @CtrlDataOperacao);
