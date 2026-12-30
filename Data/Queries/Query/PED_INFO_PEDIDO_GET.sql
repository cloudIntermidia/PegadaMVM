-- PRO_PEDIDO_INFO do PegadaMV, pedido do ERP: nao tem dias de faturamento antecipado nem preco liquido.
SELECT CP.Descricao AS CondicaoPagamento,
       X.DiasBonificacao,
       X.CodSemana AS Semana,
       (SELECT T.Nome FROM TBT_PESSOA T
         WHERE T.CodPessoa = CASE WHEN X.CodTransportadora LIKE 'T%' THEN X.CodTransportadora ELSE 'T' || X.CodTransportadora END
           AND T.IndAtivo = '1') AS Transportadora,
       X.Observacoes,
       IFNULL(X.AcePar = 1, 0) AS FatParcial,
       IFNULL(X.IndFaturamentoAntecipado = 2, 0) AS FatAntecipado
  FROM TBT_PEDIDO X
       LEFT JOIN TBT_CONDICAO_PAGAMENTO CP ON CP.CodCondicaoPagamento = X.CodCondicaoPagamento
 WHERE X.CodPedido = @Codigo
 LIMIT 1;
