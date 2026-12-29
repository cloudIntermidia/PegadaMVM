INSERT OR REPLACE INTO TBT_ATENDIMENTO
	(CodAtendimento, CodInstalacao, CodMarca, CodUsuario, Descricao, IndAberto, TipoClienteAtendimento,
	 CodTabelaPreco, ConfiguracaoAtendimento, Markup, IndAplicaMarkup, CtrlDataOperacao)
VALUES (@CodAtendimento, @CodInstalacao, @CodMarca, @CodUsuario, @Descricao, 1, @TipoClienteAtendimento,
        @CodTabelaPreco, @ConfiguracaoAtendimento, @Markup, @IndAplicaMarkup, @CtrlDataOperacao);
