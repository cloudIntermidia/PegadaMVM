SELECT CodFabrica, CodTransportadora, NULL AS CodRedespacho, CodSemana, DiasBonificacao, AceitaFaturamentoAntecipado, Observacoes
  FROM TBT_CARRINHO WHERE CodCarrinho = @Codigo LIMIT 1;
