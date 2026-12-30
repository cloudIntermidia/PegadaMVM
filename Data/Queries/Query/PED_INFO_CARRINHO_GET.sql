-- PRO_PEDIDO_INFO do PegadaMV, carrinho.
SELECT CP.Descricao AS CondicaoPagamento,
       X.DiasBonificacao,
       X.CodSemana AS Semana,
       (SELECT T.Nome FROM TBT_PESSOA T
         WHERE T.CodPessoa = CASE WHEN X.CodTransportadora LIKE 'T%' THEN X.CodTransportadora ELSE 'T' || X.CodTransportadora END
           AND T.IndAtivo = '1') AS Transportadora,
       X.Observacoes,
       IFNULL(X.AceitaFaturamentoParcial = 1, 0) AS FatParcial,
       IFNULL(X.AceitaFaturamentoAntecipado = 2, 0) AS FatAntecipado,
       X.DiasFatAntecipado,
       IFNULL(X.IndPrecoLiquido = 1, 0) AS PrecoLiquido
  FROM TBT_CARRINHO X
       LEFT JOIN TBT_CONDICAO_PAGAMENTO CP ON CP.CodCondicaoPagamento = X.CodCondicaoPagamento
 WHERE X.CodCarrinho = @Codigo
 LIMIT 1;
