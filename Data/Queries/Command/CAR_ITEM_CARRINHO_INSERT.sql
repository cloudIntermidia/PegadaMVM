INSERT INTO TBT_ITEM_CARRINHO
	(CodCarrinho, CodItemCarrinho, CodProduto, CodGrade, QtdCaixa, QtdTotal, ValorUnitario, ValorUnitarioLiquido,
	 CodTabelaPreco, ItemSemGrade, IndPrecoEditado, PercDesc1, PercDesc2, PercDesc3, PercDesc4, PercDesc5, CtrlDataOperacao,
	 CodItemProntaEntrega, DataDisponibilidade, Localizacao, NomeLoja, Agrupador)
VALUES
	(@CodCarrinho, @CodItemCarrinho, @CodProduto, @CodGrade, @QtdCaixa, @QtdTotal, @ValorUnitario, @ValorUnitario,
	 @CodTabelaPreco, @ItemSemGrade, 0, 0, @PercDesc2, @PercDesc3, @PercDesc4, @PercDesc5, @Agora,
	 @CodItemProntaEntrega, @DataDisponibilidade, @Localizacao, @NomeLoja, @Agrupador);
