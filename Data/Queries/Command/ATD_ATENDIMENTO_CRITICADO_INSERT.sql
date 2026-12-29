INSERT INTO TBT_ATENDIMENTO
	(CodAtendimento, CodUsuario, CodMarca, CodInstalacao, Descricao, IndAberto, CodCondicaoPagamento,
	 TipoClienteAtendimento, CodTabelaPreco, IndFechado, CodPessoaPreposto, CodPessoaRepresentante,
	 Markup, IndAplicaMarkup, CtrlDataOperacao)
VALUES (@CodAtendimento, @CodUsuario, @CodMarca, @CodInstalacao, @Descricao, 1, @CodCondicaoPagamento,
        'C', @CodTabelaPreco, 0, @CodPessoaPreposto, @CodPessoaRepresentante,
        0, @IndAplicaMarkup, @CtrlDataOperacao);
