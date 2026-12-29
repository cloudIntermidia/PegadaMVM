-- CriarCarrinhoCommand do PegadaMV: condicoes do atendimento e preferencias de faturamento do cliente.
INSERT INTO TBT_CARRINHO
	(CodCarrinho, CodMarca, CodPessoaCliente, CodPessoaRepresentante, CodPessoaPreposto, CodSituacaoPedido,
	 CodTipoPedido, CodUsuario, CodInstalacao, CodAtendimento, CodTabelaPreco, CodCondicaoPagamento, PrazoMedio,
	 PrazoAdicional, PedidoBonificado, DataEmissao, DataEntrega, CodSemana, CodFabrica, CodAgrupamentoLinha,
	 CodPaisGrade, IndPrecoLiquido, CodGrupoCliente, AceitaFaturamentoAntecipado, AceitaFaturamentoParcial,
	 QtdTotal, ValorTotal, ID, CtrlDataOperacao)
SELECT @CodCarrinho, @CodMarca, @CodPessoaCliente, @CodPessoaRepresentante, @CodPessoaPreposto, '1',
       @CodTipoPedido, @CodUsuario, @CodInstalacao, A.CodAtendimento, @CodTabelaPreco, NULLIF(A.CodCondicaoPagamento, ''), A.PrazoMedio,
       A.PrazoAdicional, A.PedidoBonificado, @Agora, @DataEntrega, @CodSemana, @CodFabrica, @CodAgrupamentoLinha,
       '0001', CASE WHEN C.CompraPrecoLiquido = 1 THEN 1 ELSE 0 END, C.CodGrupoCliente,
       CASE WHEN IFNULL(NULLIF(C.IntFatAntecipado, ''), C.IndFatAntecipado) = '1' THEN '2' ELSE '1' END,
       CASE WHEN C.IndFatParcial = '1' THEN '2' ELSE '1' END,
       0, 0, (SELECT IFNULL(MAX(ID), 0) + 1 FROM TBT_CARRINHO), @Agora
FROM TBT_ATENDIMENTO A
LEFT JOIN TBT_CLIENTE C ON C.CodPessoaCliente = @CodPessoaCliente
WHERE A.CodAtendimento = @CodAtendimento;
