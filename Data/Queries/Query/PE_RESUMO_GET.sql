-- PRO_RESUMO_PE_GET do PegadaMV: estoque do produto no CD, separado em caixa, futuro e avulso.
SELECT IFNULL(SUM(CASE WHEN DataDisponibilidade IS NULL AND Futuro = 0 AND Avulso = 0 THEN Pares END), 0) AS Caixa,
       IFNULL(SUM(CASE WHEN DataDisponibilidade IS NOT NULL AND IndProntaEntrega = 1 THEN Pares END), 0) AS Futuro,
       IFNULL(SUM(CASE WHEN Avulso = 1 THEN Pares END), 0) AS Avulso
FROM (
	SELECT IPE.DataDisponibilidade, P.IndProntaEntrega,
	       IFNULL(IPE.IndEstoqueFuturo, 0) AS Futuro, IFNULL(IPE.IndEstoqueAvulso, 0) AS Avulso,
	       MAX(0, IPE.Quantidade - CASE WHEN IPE.IndEstoqueAvulso > 0 THEN IFNULL(CA.Pares, 0) ELSE 0 END) AS Pares
	FROM TBT_ITEM_PRONTA_ENTREGA IPE
	INNER JOIN TBT_PRODUTO P ON P.CodProduto = IPE.CodProduto
	LEFT JOIN (
		SELECT IC.CodItemProntaEntrega, SUM(G.Qtd * IFNULL(NULLIF(IC.QtdCaixa, 0), 1)) AS Pares
		FROM TBT_ITEM_CARRINHO IC
		INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho
		INNER JOIN TBT_GRADE_ITEM_CARRINHO G ON G.CodCarrinho = IC.CodCarrinho AND G.CodItemCarrinho = IC.CodItemCarrinho
		WHERE IC.CodProduto = @CodProduto AND C.CodTipoPedido = '7' AND C.CodSituacaoPedido IN ('1', '3', '99')
		GROUP BY IC.CodItemProntaEntrega
	) CA ON CA.CodItemProntaEntrega = IPE.CodItemProntaEntrega
	WHERE IPE.CodProduto = @CodProduto AND IPE.CodFabrica = @CodFabrica
	  AND EXISTS (SELECT 1 FROM TBT_PESSOA_CD PCD WHERE PCD.CodPessoa = @CodPessoaCD AND PCD.CodFabrica = IPE.CodFabrica)
	  AND (IPE.IndEstoqueAvulso > 0 OR IPE.CodItemProntaEntrega NOT IN (
		SELECT IC.CodItemProntaEntrega
		FROM TBT_ITEM_CARRINHO IC
		INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho AND C.CodSituacaoPedido IN ('1', '99')
		WHERE IC.CodProduto = @CodProduto AND IC.CodItemProntaEntrega IS NOT NULL))
);
