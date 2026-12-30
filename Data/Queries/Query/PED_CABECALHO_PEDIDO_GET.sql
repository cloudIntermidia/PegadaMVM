-- Campos da planilha que a lista nao traz (BuscarCabecalhoAsync do PegadaMV): a fabrica e a do carrinho de origem.
SELECT C.CodFabrica, P.CodTransportadora, P.CodRedespacho, P.CodSemana, P.DiasBonificacao, P.AceitaFaturamentoAntecipado, P.Observacoes
  FROM TBT_PEDIDO P LEFT JOIN TBT_CARRINHO C ON C.CodCarrinho = P.CodCarrinho WHERE P.CodPedido = @Codigo LIMIT 1;
