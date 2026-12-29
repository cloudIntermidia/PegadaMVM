-- CARRINHO_UPDATE_QTD do PegadaMV: descontos, markup, valores e totais do carrinho. Roda depois de toda gravacao de
-- item, dentro da mesma transacao. Um comando por ponto e virgula e so o parametro CodCarrinho
-- (ver CarrinhoService.AtualizarValores).
DELETE FROM TBT_GRADE_ITEM_CARRINHO WHERE CodCarrinho = @CodCarrinho AND Qtd = 0;

-- O item sem grade fica com quantidade 0 ate a grade ser informada no carrinho.
DELETE FROM TBT_ITEM_CARRINHO WHERE CodCarrinho = @CodCarrinho AND QtdTotal = 0 AND IFNULL(ItemSemGrade, 0) = 0;

-- Condicao de pagamento do cliente, se valer para as tabelas do representante.
UPDATE TBT_CARRINHO
SET CodCondicaoPagamento = (
	SELECT CP.CodCondicaoPagamento
	FROM TBT_CLIENTE CLI
	INNER JOIN TBT_CONDICAO_PAGAMENTO CP ON CP.CodCondicaoPagamento = CLI.CodCondicaoPagamento AND CP.IndAtivo = 1
	INNER JOIN TBT_TABELA_PRECO_COND_PGTO PGTO ON PGTO.CodCondicaoPagamento = CP.CodCondicaoPagamento
	INNER JOIN TBT_PESSOA_TABELA_PRECO PTP ON PTP.CodTabelaPreco = PGTO.CodTabelaPreco
	WHERE CLI.CodPessoaCliente = TBT_CARRINHO.CodPessoaCliente
	  AND PTP.CodPessoa = TBT_CARRINHO.CodPessoaRepresentante
	LIMIT 1
)
WHERE CodCarrinho = @CodCarrinho AND CodCondicaoPagamento IS NULL;

-- Percentual financeiro da condicao. Vem como texto com virgula.
UPDATE TBT_ITEM_CARRINHO
SET PercDesc1 = IFNULL((
	SELECT CAST(REPLACE(TRIM(PGTO.Custom1), ',', '.') AS REAL)
	FROM TBT_CARRINHO C
	INNER JOIN TBT_TABELA_PRECO_COND_PGTO PGTO ON PGTO.CodTabelaPreco = C.CodTabelaPreco AND PGTO.CodCondicaoPagamento = C.CodCondicaoPagamento
	WHERE C.CodCarrinho = TBT_ITEM_CARRINHO.CodCarrinho
	LIMIT 1
), 0)
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_CARRINHO
SET IsAplicaMarkup = (SELECT PermiteAjustePreco FROM TBT_CLIENTE CLI WHERE CLI.CodPessoaCliente = TBT_CARRINHO.CodPessoaCliente),
    Markup = (SELECT Markup FROM TBT_CLIENTE CLI WHERE CLI.CodPessoaCliente = TBT_CARRINHO.CodPessoaCliente)
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET IsAplicaMarkup = (SELECT C.IsAplicaMarkup FROM TBT_CARRINHO C WHERE C.CodCarrinho = TBT_ITEM_CARRINHO.CodCarrinho)
WHERE CodCarrinho = @CodCarrinho;

-- Markup do mais especifico (produto) para o mais geral. Quem teve o preco liquido editado mantem o seu.
UPDATE TBT_ITEM_CARRINHO
SET Markup = CASE WHEN IsAplicaMarkup = 1 THEN (
	SELECT MA.Markup
	FROM TBT_CARRINHO CA
	INNER JOIN TBT_CLIENTE C ON C.CodPessoaCliente = CA.CodPessoaCliente
	INNER JOIN TBT_PRODUTO P ON P.CodProduto = TBT_ITEM_CARRINHO.CodProduto
	INNER JOIN TBT_MARKUP_ATRIBUTO MA ON MA.CodAtributo IN (P.IDProduto, P.IDModelo, P.IDLinha, P.IDSubCategoria, P.IDCategoria, '-1')
	WHERE CA.CodCarrinho = TBT_ITEM_CARRINHO.CodCarrinho
	  AND (MA.CodPessoaCliente = C.CodPessoaCliente OR MA.CodPessoaCliente = '-1')
	  AND (MA.CodGrupoCliente = C.CodGrupoCliente OR MA.CodGrupoCliente = '-1')
	  AND MA.IndAtivo = 1
	ORDER BY CASE MA.CodAtributo WHEN P.IDProduto THEN 1 WHEN P.IDModelo THEN 2 WHEN P.IDLinha THEN 3
	                             WHEN P.IDSubCategoria THEN 4 WHEN P.IDCategoria THEN 5 ELSE 6 END
	LIMIT 1
) ELSE 0 END
WHERE CodCarrinho = @CodCarrinho AND IFNULL(IndPrecoEditado, 0) = 0;

-- Descontos em cascata, arredondados a cada passo.
UPDATE TBT_ITEM_CARRINHO SET ValorUnitarioLiquidoOriginal = ValorUnitario WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquidoOriginal = ROUND(ValorUnitarioLiquidoOriginal - ValorUnitarioLiquidoOriginal * IFNULL(PercDesc1, 0) / 100.0, 2)
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquidoOriginal = ROUND(ValorUnitarioLiquidoOriginal - ValorUnitarioLiquidoOriginal * IFNULL(PercDesc2, 0) / 100.0, 2)
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquidoOriginal = ROUND(ValorUnitarioLiquidoOriginal - ValorUnitarioLiquidoOriginal * IFNULL(PercDesc3, 0) / 100.0, 2)
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquidoOriginal = ROUND(ValorUnitarioLiquidoOriginal - ValorUnitarioLiquidoOriginal * IFNULL(PercDesc4, 0) / 100.0, 2)
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquidoOriginal = ROUND(ValorUnitarioLiquidoOriginal - ValorUnitarioLiquidoOriginal * IFNULL(PercDesc5, 0) / 100.0, 2)
WHERE CodCarrinho = @CodCarrinho;

-- Com markup, o liquido parte do PVL da tabela.
UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquido = CASE WHEN IsAplicaMarkup = 1 AND IFNULL(Markup, 0) > 0 THEN ROUND((
	SELECT ITP.PrecoPVL - ITP.PrecoPVL * CAST(ITP.Desconto AS REAL) / 100
	FROM TBT_ITEM_TABELA_PRECO ITP
	WHERE ITP.CodProduto = TBT_ITEM_CARRINHO.CodProduto AND ITP.CodTabelaPreco = TBT_ITEM_CARRINHO.CodTabelaPreco
) / Markup, 2) ELSE ValorUnitarioLiquidoOriginal END
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_ITEM_CARRINHO
SET ValorUnitarioLiquidoDif = CASE WHEN IsAplicaMarkup = 1 AND IFNULL(Markup, 0) > 0
	THEN ROUND(ValorUnitarioLiquidoOriginal - ValorUnitarioLiquido, 2) ELSE NULL END
WHERE CodCarrinho = @CodCarrinho;

UPDATE TBT_CARRINHO
SET QtdTotal = (SELECT SUM(IC.QtdCaixa * IC.QtdTotal) FROM TBT_ITEM_CARRINHO IC WHERE IC.CodCarrinho = TBT_CARRINHO.CodCarrinho AND IC.StatusFilho IS NULL),
    ValorTotal = (SELECT SUM(IC.QtdCaixa * IC.QtdTotal * IC.ValorUnitario) FROM TBT_ITEM_CARRINHO IC WHERE IC.CodCarrinho = TBT_CARRINHO.CodCarrinho AND IC.StatusFilho IS NULL),
    ValorTotalLiquido = (SELECT SUM(IC.QtdCaixa * IC.QtdTotal * IC.ValorUnitarioLiquido) FROM TBT_ITEM_CARRINHO IC WHERE IC.CodCarrinho = TBT_CARRINHO.CodCarrinho AND IC.StatusFilho IS NULL)
WHERE CodCarrinho = @CodCarrinho;

-- Fabrica do lote da pronta entrega ou, no pedido normal, a da linha.
UPDATE TBT_ITEM_CARRINHO
SET CodFabrica = COALESCE(
	(SELECT IPE.CodFabrica FROM TBT_ITEM_PRONTA_ENTREGA IPE WHERE IPE.CodItemProntaEntrega = TBT_ITEM_CARRINHO.CodItemProntaEntrega),
	(SELECT L.CodFabrica
	 FROM TBT_PRODUTO P
	 JOIN TBT_MODELO M ON M.CodModelo = P.CodModelo AND M.CodMarca = P.CodMarca
	 JOIN TBT_LINHA L ON L.CodLinha = M.CodLinha
	 WHERE P.CodProduto = TBT_ITEM_CARRINHO.CodProduto LIMIT 1))
WHERE CodCarrinho = @CodCarrinho AND CodFabrica IS NULL;
