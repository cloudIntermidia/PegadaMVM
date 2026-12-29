UPDATE TBT_CARRINHO
SET CodCondicaoPagamento = @CodCondicaoPagamento, DataEntrega = @DataEntrega, CifFob = 'F', CodTransportadora = NULL,
    AceitaFaturamentoAntecipado = @FaturamentoAntecipado, AceitaFaturamentoParcial = @FaturamentoParcial, CodSemana = @CodSemana,
    PercentualComissaoRep = @PercentualComissaoRep, DiasBonificacao = @DiasBonificacao, OrdemCompra = @OrdemCompra,
    DiasFatAntecipado = @DiasFatAntecipado, IndPrecoLiquido = @IndPrecoLiquido, CodClienteEntrega = @CodClienteEntrega
WHERE CodCarrinho = @CodCarrinho;
