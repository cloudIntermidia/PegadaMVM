-- Pares de uma linha da lista, com a mesma regra de carrinho da PE_LISTA_GET. O avulso usa o saldo da propria grade.
SELECT IFNULL(SUM(IPE.Quantidade), 0)
FROM TBT_ITEM_PRONTA_ENTREGA IPE
WHERE IPE.CodProduto = @CodProduto AND IPE.CodFabrica = @CodFabrica
  AND IFNULL(IPE.IndEstoqueAvulso, 0) = 0
  AND CASE WHEN IPE.DataDisponibilidade IS NULL THEN 'DISPONIVEL' ELSE strftime('%d/%m/%Y', IPE.DataDisponibilidade) END = @DataDisponibilidade
  AND IPE.CodItemProntaEntrega NOT IN (
	SELECT IC.CodItemProntaEntrega
	FROM TBT_ITEM_CARRINHO IC
	INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho AND C.CodSituacaoPedido IN ('1', '99')
	WHERE IC.CodProduto = @CodProduto AND IC.CodItemProntaEntrega IS NOT NULL);
