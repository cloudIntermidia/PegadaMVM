UPDATE TBT_CARRINHO
SET (CodCondicaoPagamento, CodTabelaPreco, AceitaFaturamentoAntecipado, AceitaFaturamentoParcial, CodAgrupamentoLinha) =
	(SELECT O.CodCondicaoPagamento, O.CodTabelaPreco, O.AceitaFaturamentoAntecipado, O.AceitaFaturamentoParcial, O.CodAgrupamentoLinha
	 FROM TBT_CARRINHO O WHERE O.CodCarrinho = @CodCarrinhoOrigem)
WHERE CodCarrinho = @CodCarrinho;
