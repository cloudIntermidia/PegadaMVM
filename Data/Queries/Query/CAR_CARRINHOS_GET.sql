-- PRO_CARRINHO_GET do PegadaMV, so com as situacoes 1 e 99 da tela. O filtro e o mesmo do CAR_QTD_CARRINHOS_GET: a lista
-- e o numero no icone tem que bater.
SELECT C.CodCarrinho,
       C.CodPedido,
       C.CodPessoaCliente,
       C.CodTipoPedido,
       C.CodSituacaoPedido,
       C.DataEmissao,
       C.DataEntrega,
       IFNULL(IC.QtdTotal, 0) AS QtdTotal,
       IFNULL(C.ValorTotal, 0) AS ValorTotal,
       ROUND(IFNULL(C.ValorTotalLiquido, 0), 2) AS ValorTotalLiquido,
       C.CodAtendimento,
       C.CifFob,
       C.PercentualComissaoRep,
       CLI.NomeFantasia,
       CLI.RazaoSocial,
       CLI.CNPJ,
       CLI.Email,
       CLI.CodGrupoCliente AS CodGrupoClienteAtual,
       C.CodGrupoCliente,
       SIT.Descricao AS Situacao,
       C.CodTabelaPreco,
       CON.CodCondicaoPagamento,
       CON.Descricao AS CondicaoPagamento,
       IFNULL(CON.QtdParcela, 0) AS QtdParcela,
       T.Descricao AS TipoPedido,
       T.TipoPedido AS TipoPedidoValida,
       IFNULL(T.IndValidaPrazo, 0) AS IndValidaPrazo,
       IFNULL(C.IndBloqueado, 0) AS IndBloqueado,
       C.CodPessoaRepresentante,
       REP.Nome AS Representante,
       PRE.Nome AS Preposto,
       PRE.Custom2 AS TelefoneRep,
       CASE WHEN C.AceitaFaturamentoParcial IS NULL
            THEN CASE WHEN CLI.IndFatParcial = 1 THEN 1 ELSE 0 END
            ELSE C.AceitaFaturamentoParcial END AS AceitaFaturamentoParcial,
       NULLIF(C.AceitaFaturamentoParcial, '') AS FaturamentoParcialGravado,
       C.AceitaFaturamentoAntecipado,
       C.CodSemana,
       C.CodFabrica,
       (SELECT MAX(IFNULL(ISG.ItemSemGrade, 0)) FROM TBT_ITEM_CARRINHO ISG WHERE ISG.CodCarrinho = C.CodCarrinho) AS NaoPossuiGrade,
       CLI.PermiteAlterarCondicao AS ClientePermiteAlterarCondicao,
       C.OrdemCompra,
       C.DiasBonificacao,
       C.DiasFatAntecipado,
       CAST(IFNULL(CLI.DiasFatAntecipado, 0) AS INTEGER) AS DiasFatAntecipadoCliente,
       IFNULL(CLI.CompraPrecoLiquido, 0) AS CompraPrecoLiquido,
       IFNULL(CLI.PermiteAjustePreco, 0) AS PermiteAjustePreco,
       C.IndPrecoLiquido,
       C.CodClienteEntrega,
       strftime('%d/%m/%Y', FS.DataInicial) || ' a ' || strftime('%d/%m/%Y', FS.DataFinal) AS SemanaFaturamento
FROM TBT_CARRINHO C
INNER JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = C.CodPessoaCliente
LEFT JOIN TBT_ATENDIMENTO A ON A.CodAtendimento = C.CodAtendimento AND A.IndAberto = 1
LEFT JOIN TBT_PESSOA REP ON REP.CodPessoa = C.CodPessoaRepresentante
LEFT JOIN TBT_PESSOA PRE ON PRE.CodPessoa = C.CodPessoaPreposto
LEFT JOIN TBT_TIPO_PEDIDO T ON T.CodTipoPedido = C.CodTipoPedido
LEFT JOIN TBT_SITUACAO_PEDIDO SIT ON SIT.CodSituacaoPedido = C.CodSituacaoPedido
LEFT JOIN TBT_CONDICAO_PAGAMENTO CON ON CON.CodCondicaoPagamento = C.CodCondicaoPagamento
LEFT JOIN TBT_FABRICA_SEMANAS FS ON FS.CodFabrica = C.CodFabrica AND FS.CodSemana = C.CodSemana
LEFT JOIN (
	SELECT CodCarrinho, SUM(QtdCaixa * QtdTotal) AS QtdTotal
	FROM TBT_ITEM_CARRINHO
	GROUP BY CodCarrinho
) IC ON IC.CodCarrinho = C.CodCarrinho
WHERE (C.CodUsuario = @CodUsuario OR C.CodPessoaRepresentante = @CodPessoa)
  AND C.CodMarca = @CodMarca
  AND C.CodSituacaoPedido IN ('1', '99')
  AND (
	(A.CodAtendimento IS NOT NULL AND C.CodAtendimento = @CodAtendimento)
	OR (
		C.CodSituacaoPedido = '99'
		AND EXISTS (
			SELECT 1
			FROM TBT_ATENDIMENTO ATC
			INNER JOIN TBT_ATENDIMENTO_CLIENTE AC ON AC.CodAtendimento = ATC.CodAtendimento
			WHERE ATC.CodAtendimento = @CodAtendimento
			  AND AC.CodPessoaCliente = C.CodPessoaCliente
			  AND CAST(ATC.CodUsuario AS INTEGER) = CAST(C.CodUsuario AS INTEGER)
		)
	)
  )
  AND NOT (C.CodSituacaoPedido = '99' AND EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = C.CodCarrinho))
GROUP BY C.CodCarrinho
ORDER BY C.CodCarrinho;
