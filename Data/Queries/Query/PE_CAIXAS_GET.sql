-- PRO_PRODUTO_ESTOQUE_GET do PegadaMV: as primeiras caixas livres de uma grade, na ordem do IDExterno. Usa os mesmos
-- criterios da PE_GRADES_GET, para nunca entregar uma caixa que a tela nao contou.
SELECT IPE.CodItemProntaEntrega, IPE.CodGrade, IPE.Agrupador, IPE.Localizacao
FROM TBT_ITEM_PRONTA_ENTREGA IPE
WHERE IPE.CodProduto = @CodProduto AND IPE.CodFabrica = @CodFabrica AND IPE.Quantidade = @ParesCaixa
  AND IPE.Agrupador = @Agrupador
  AND IFNULL(IPE.IndEstoqueAvulso, 0) = 0
  AND CASE WHEN IPE.DataDisponibilidade IS NULL THEN 'DISPONIVEL' ELSE strftime('%d/%m/%Y', IPE.DataDisponibilidade) END = @DataDisponibilidade
  AND IPE.CodItemProntaEntrega NOT IN (
	SELECT IC.CodItemProntaEntrega
	FROM TBT_ITEM_CARRINHO IC
	INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho AND C.CodTipoPedido = '7' AND C.CodSituacaoPedido IN ('1', '3', '99')
	WHERE IC.CodProduto = @CodProduto AND IC.CodItemProntaEntrega IS NOT NULL)
ORDER BY IPE.IDExterno
LIMIT @Quantidade;
