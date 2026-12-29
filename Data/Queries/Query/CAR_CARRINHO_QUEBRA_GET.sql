-- PRO_CARRINHO_QUEBRA do PegadaMV: carrinho aberto que pode receber o item. '-1' nao quebra por aquele campo.
SELECT C.CodCarrinho
FROM TBT_CARRINHO C
JOIN TBT_ITEM_CARRINHO IC ON IC.CodCarrinho = C.CodCarrinho
WHERE C.CodSituacaoPedido IN ('1', '99')
  AND NOT (C.CodSituacaoPedido = '99' AND EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = C.CodCarrinho))
  AND C.CodSemana = @CodSemana
  AND C.CodTabelaPreco = @CodTabelaPreco
  AND (@CodAgrupamentoLinha = '-1' OR C.CodAgrupamentoLinha = @CodAgrupamentoLinha)
  AND (@CodFabrica = '-1' OR C.CodFabrica = @CodFabrica)
  AND C.CodTipoPedido = @CodTipoPedido
  AND C.CodPessoaCliente = @CodPessoaCliente
  AND C.CodPessoaRepresentante = @CodPessoaRepresentante
  AND (@CodPessoaPreposto = '-1' OR C.CodPessoaPreposto = @CodPessoaPreposto)
  AND C.CodMarca = @CodMarca
LIMIT 1;
