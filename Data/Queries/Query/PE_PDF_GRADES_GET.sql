-- PRO_GRADES_PE_PDF_GET do PegadaMV (derivacoesForProdutoPDF do PegadaIOS), lida de uma vez para todos os produtos.
-- Difere da PE_GRADES_GET da tela: inclui o avulso e so tira a caixa que esta em carrinho de Pronta Entrega nao
-- cancelado e que ainda nao virou pedido.
SELECT IPE.CodProduto, IPE.CodFabrica,
       CASE WHEN IFNULL(IPE.IndEstoqueAvulso, 0) > 0 THEN 'AVULSO'
            WHEN IPE.DataDisponibilidade IS NULL THEN 'DISPONIVEL'
            ELSE strftime('%d/%m/%Y', IPE.DataDisponibilidade) END AS Disponibilidade,
       IPE.Agrupador,
       COUNT(*) AS QtdCaixas
FROM TBT_ITEM_PRONTA_ENTREGA IPE
WHERE IPE.Quantidade > 0
  AND IPE.CodItemProntaEntrega NOT IN (
	SELECT IC.CodItemProntaEntrega
	FROM TBT_CARRINHO C
	CROSS JOIN TBT_ITEM_CARRINHO IC ON IC.CodCarrinho = C.CodCarrinho
	WHERE C.CodTipoPedido = '7' AND C.CodSituacaoPedido NOT IN ('7', '77') AND IC.CodItemProntaEntrega IS NOT NULL
	  AND NOT (C.CodSituacaoPedido = '99' AND EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = C.CodCarrinho)))
GROUP BY 1, 2, 3, IPE.Agrupador, IPE.Quantidade
ORDER BY 1, 2, 3, IPE.Agrupador, IPE.Quantidade;
