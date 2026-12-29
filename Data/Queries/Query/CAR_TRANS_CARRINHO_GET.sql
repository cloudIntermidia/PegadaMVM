SELECT C.CodCarrinho, C.CodMarca, C.CodTabelaPreco, C.CodTipoPedido, C.CodSituacaoPedido, C.CodPessoaRepresentante, C.CodPessoaPreposto,
       C.CodPessoaCliente, CAST(C.CodUsuario AS TEXT) AS CodUsuario, C.OrdemCompra, C.CodAtendimento, C.DataEmissao, C.DataEntrega, C.ValorTotal,
       C.ValorTotalLiquido, CLI.Email, C.Observacoes, C.QtdTotal, C.CodSemana, C.CodFabrica, C.CodTransportadora,
       CAST(C.CodAgrupamentoLinha AS TEXT) AS CodAgrupamentoLinha, C.CodInstalacao, C.CodCondicaoEspecial, C.CodPaisGrade, C.CodCondicaoPagamento,
       IFNULL(C.IndPrecoLiquido, 0) AS IndPrecoLiquido
FROM TBT_CARRINHO C
LEFT JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = C.CodPessoaCliente
WHERE C.CodCarrinho = @CodCarrinho;
