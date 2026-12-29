-- PRO_GRADES_PE_GET do PegadaMV: caixas livres do produto no CD e na disponibilidade da linha, juntas por grade.
SELECT IPE.Agrupador, IPE.CodGrade,
       COUNT(DISTINCT IPE.CodItemProntaEntrega) AS QtdCaixas,
       IPE.Quantidade AS ParesCaixa
FROM TBT_ITEM_PRONTA_ENTREGA IPE
WHERE IPE.CodProduto = @CodProduto AND IPE.CodFabrica = @CodFabrica AND IPE.Quantidade > 0
  AND IFNULL(IPE.IndEstoqueAvulso, 0) = 0
  AND CASE WHEN IPE.DataDisponibilidade IS NULL THEN 'DISPONIVEL' ELSE strftime('%d/%m/%Y', IPE.DataDisponibilidade) END = @DataDisponibilidade
  AND IPE.CodItemProntaEntrega NOT IN (
	SELECT IC.CodItemProntaEntrega
	FROM TBT_ITEM_CARRINHO IC
	INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho AND C.CodTipoPedido = '7' AND C.CodSituacaoPedido IN ('1', '3', '99')
	WHERE IC.CodProduto = @CodProduto AND IC.CodItemProntaEntrega IS NOT NULL)
GROUP BY IPE.Agrupador, IPE.Quantidade;
