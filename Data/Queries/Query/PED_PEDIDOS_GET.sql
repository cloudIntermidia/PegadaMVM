-- PRO_PEDIDO_GET do PegadaMV: carrinhos ainda sem pedido (Origem C) e pedidos do ERP (Origem P). Acesso, Filtros,
-- Niveis e Referencia sao trechos montados pelo PedidoService; os dois ultimos valem para o item I.
SELECT * FROM (
    SELECT 'C' AS Origem,
           P.CodCarrinho, P.CodPedido, P.OrdemCompra, P.Observacoes, P.CodPessoaCliente, P.CodCondicaoPagamento, P.CodTipoPedido,
           P.CodSituacaoPedido, P.DataEmissao, P.DataEntrega, P.QtdTotal,
           P.ValorTotalLiquido AS ValorTotal,
           P.CodAtendimento, P.CodUsuario, P.CodMarca, P.CifFob, P.CodPessoaRepresentante, P.CodPessoaPreposto,
           P.AceitaFaturamentoAntecipado,
           RTRIM(CLI.RazaoSocial) AS RazaoSocial,
           CP.Descricao AS CondicaoPagamento,
           SP.Descricao AS Situacao,
           TP.Descricao AS TipoPedido,
           TP.TipoPedido AS TipoPedidoValida,
           CLI.CodGrupoCliente, CLI.NomeFantasia, CLI.CNPJ,
           REP.Nome AS Representante,
           PRE.Custom2 AS TelefoneRep,
           CLI.Email AS Email,
           P.DiasBonificacao, P.CodSemana,
           strftime('%d/%m/%Y', FS.DataInicial) || ' a ' || strftime('%d/%m/%Y', FS.DataFinal) AS SemanaFaturamento,
           TPR.CodTabelaPreco,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal) FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho) AS QtdTotalItens,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal * I.ValorUnitario) FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho) AS ValorTotalItens,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal * I.ValorUnitarioLiquido) FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho) AS ValorTotalLiquido,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal) FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho {Niveis} {Referencia}) AS QtdTotalItensFiltrados,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal * I.ValorUnitario) FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho {Niveis} {Referencia}) AS ValorTotalItensFiltrados
      FROM TBT_CARRINHO P
           LEFT JOIN TBT_SITUACAO_PEDIDO SP ON SP.CodSituacaoPedido = P.CodSituacaoPedido
           LEFT JOIN TBT_TIPO_PEDIDO TP ON TP.CodTipoPedido = P.CodTipoPedido
           LEFT JOIN TBT_CONDICAO_PAGAMENTO CP ON CP.CodCondicaoPagamento = P.CodCondicaoPagamento
           LEFT JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = P.CodPessoaCliente
           LEFT JOIN TBT_PESSOA REP ON REP.CodPessoa = P.CodPessoaRepresentante
           LEFT JOIN TBT_PESSOA PRE ON PRE.CodPessoa = P.CodPessoaPreposto
           LEFT JOIN TBT_FABRICA_SEMANAS FS ON FS.CodFabrica = P.CodFabrica AND FS.CodSemana = P.CodSemana
           LEFT JOIN TBT_TABELA_PRECO TPR ON TPR.CodTabelaPreco = P.CodTabelaPreco
     WHERE {Acesso}
       AND NOT EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodCarrinho = P.CodCarrinho)
       AND NOT EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = P.CodPedido)
       AND P.CodSituacaoPedido <> '77'
       AND @NotaFiscal IS NULL
       AND (@Numero IS NULL OR P.CodCarrinho LIKE '%' || @Numero || '%' OR P.CodPedido LIKE '%' || @Numero || '%')
       AND (@CadastroInicial IS NULL OR P.DataEmissao >= @CadastroInicial)
       AND (@CadastroFinal IS NULL OR P.DataEmissao <= @CadastroFinal)
       {Filtros}
       AND ({SemReferencia} OR EXISTS (SELECT 1 FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho {Referencia}))
       AND ({SemNiveis} OR EXISTS (SELECT 1 FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho {Niveis}))
     GROUP BY P.CodCarrinho, P.CodPedido

    UNION

    SELECT 'P' AS Origem,
           P.CodCarrinho, P.CodPedido, P.OrdemCompra, P.Observacoes, P.CodPessoaCliente, P.CodCondicaoPagamento, P.CodTipoPedido,
           P.CodSituacaoPedido, P.DataEmissao, P.DataEntrega, P.QtdTotal,
           P.ValorTotal,
           P.CodAtendimento, P.CodUsuario, P.CodMarca, NULL AS CifFob, P.CodPessoaRepresentante, P.CodPessoaPreposto,
           P.IndFaturamentoAntecipado AS AceitaFaturamentoAntecipado,
           RTRIM(CLI.RazaoSocial) AS RazaoSocial,
           CP.Descricao AS CondicaoPagamento,
           SP.Descricao AS Situacao,
           TP.Descricao AS TipoPedido,
           TP.TipoPedido AS TipoPedidoValida,
           CLI.CodGrupoCliente, CLI.NomeFantasia, CLI.CNPJ,
           REP.Nome AS Representante,
           PRE.Custom2 AS TelefoneRep,
           IFNULL(NULLIF(P.Email, ''), CLI.Email) AS Email,
           P.DiasBonificacao, P.CodSemana,
           strftime('%d/%m/%Y', FS.DataInicial) || ' a ' || strftime('%d/%m/%Y', FS.DataFinal) AS SemanaFaturamento,
           TPR.CodTabelaPreco,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal) FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido) AS QtdTotalItens,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal * I.ValorUnitario) FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido) AS ValorTotalItens,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal * I.ValorUnitarioLiquido) FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido) AS ValorTotalLiquido,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal) FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido {Niveis} {Referencia}) AS QtdTotalItensFiltrados,
           (SELECT SUM(I.QtdCaixa * I.QtdTotal * I.ValorUnitario) FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido {Niveis} {Referencia}) AS ValorTotalItensFiltrados
      FROM TBT_PEDIDO P
           LEFT JOIN TBT_SITUACAO_PEDIDO SP ON SP.CodSituacaoPedido = P.CodSituacaoPedido
           LEFT JOIN TBT_TIPO_PEDIDO TP ON TP.CodTipoPedido = P.CodTipoPedido
           LEFT JOIN TBT_CONDICAO_PAGAMENTO CP ON CP.CodCondicaoPagamento = P.CodCondicaoPagamento
           LEFT JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = P.CodPessoaCliente
           LEFT JOIN TBT_PESSOA REP ON REP.CodPessoa = P.CodPessoaRepresentante
           LEFT JOIN TBT_PESSOA PRE ON PRE.CodPessoa = P.CodPessoaPreposto
           LEFT JOIN TBT_TABELA_PRECO TPR ON TPR.CodTabelaPreco = P.CodTabelaPreco
           LEFT JOIN TBT_CARRINHO C ON C.CodPedido = RTRIM(P.CodPedido) AND C.CodPedido <> ''
           -- Fabrica do proprio pedido; sem ela, a do carrinho de origem.
           LEFT JOIN TBT_FABRICA_SEMANAS FS ON FS.CodFabrica = COALESCE(NULLIF(P.CodFabrica, ''), C.CodFabrica) AND FS.CodSemana = P.CodSemana
     WHERE {Acesso}
       AND EXISTS (SELECT 1 FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido AND (@NotaFiscal IS NULL OR I.NumeroNF LIKE '%' || @NotaFiscal || '%'))
       AND (@Numero IS NULL OR P.CodCarrinho LIKE '%' || @Numero || '%' OR P.CodPedido LIKE '%' || @Numero || '%'
            OR P.CodPedidoRepresentante LIKE '%' || @Numero || '%')
       AND (@CadastroInicial IS NULL OR P.DataCadastro >= @CadastroInicial)
       AND (@CadastroFinal IS NULL OR P.DataCadastro <= @CadastroFinal)
       {Filtros}
       AND ({SemReferencia} OR EXISTS (SELECT 1 FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido {Referencia}))
       AND ({SemNiveis} OR EXISTS (SELECT 1 FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido {Niveis}))
     GROUP BY P.CodCarrinho, P.CodPedido
) T
ORDER BY T.DataEntrega DESC, T.CodPedido;
