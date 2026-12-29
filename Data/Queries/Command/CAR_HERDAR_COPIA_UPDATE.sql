UPDATE TBT_CARRINHO
SET (CodDeposito, PercentualDesconto, DataEntrega, AceitaFaturamentoAntecipado, CodCondicaoPagamento, PrazoMedio, Observacoes, OrdemCompra, CodSemana) =
	(SELECT O.CodDeposito, O.PercentualDesconto, O.DataEntrega, O.AceitaFaturamentoAntecipado, O.CodCondicaoPagamento, O.PrazoMedio, O.Observacoes, O.OrdemCompra, O.CodSemana
	 FROM TBT_CARRINHO O WHERE O.CodCarrinho = @CodCarrinhoOrigem),
    PercentualDesconto1 = 0, PercentualDesconto2 = 0, PercentualDesconto3 = 0, PercentualDesconto4 = 0, PercentualDesconto5 = 0,
    CodPedidoOrigem = @CodCarrinhoOrigem
WHERE CodCarrinho = @CodCarrinho;
