-- PRO_CARRINHO_QUEBRA do Pegada para a pronta entrega: mesmo CD e so itens da mesma categoria de estoque (AVULSO,
-- DISPONIVEL ou FUTURA, com todas as datas juntas). Nao quebra por semana nem por agrupamento de linha.
SELECT C.CodCarrinho
FROM TBT_CARRINHO C
JOIN TBT_ITEM_CARRINHO IC ON IC.CodCarrinho = C.CodCarrinho
WHERE C.CodSituacaoPedido IN ('1', '99')
  AND NOT (C.CodSituacaoPedido = '99' AND EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = C.CodCarrinho))
  AND C.CodTabelaPreco = @CodTabelaPreco
  AND C.CodFabrica = @CodFabrica
  AND C.CodTipoPedido = @CodTipoPedido
  AND C.CodPessoaCliente = @CodPessoaCliente
  AND C.CodPessoaRepresentante = @CodPessoaRepresentante
  AND (@CodPessoaPreposto = '-1' OR C.CodPessoaPreposto = @CodPessoaPreposto)
  AND C.CodMarca = @CodMarca
  AND NOT EXISTS (
	SELECT 1
	FROM TBT_ITEM_CARRINHO IC2
	WHERE IC2.CodCarrinho = C.CodCarrinho
	  AND CASE WHEN EXISTS (SELECT 1 FROM TBT_ITEM_PRONTA_ENTREGA IPE
	                        WHERE IPE.CodItemProntaEntrega = IC2.CodItemProntaEntrega AND IPE.IndEstoqueAvulso > 0) THEN 'AVULSO'
	           WHEN IFNULL(IC2.DataDisponibilidade, 'DISPONIVEL') IN ('DISPONIVEL', 'NULL', '') THEN 'DISPONIVEL'
	           ELSE 'FUTURA' END <> @Categoria
  )
LIMIT 1;
