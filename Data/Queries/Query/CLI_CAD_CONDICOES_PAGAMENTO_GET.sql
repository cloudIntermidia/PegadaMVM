SELECT DISTINCT CP.CodCondicaoPagamento AS Codigo, CP.Descricao
FROM TBT_CONDICAO_PAGAMENTO CP
JOIN TBT_TABELA_PRECO_COND_PGTO PGTO ON PGTO.CodCondicaoPagamento = CP.CodCondicaoPagamento
JOIN TBT_PESSOA_TABELA_PRECO PTP ON PTP.CodTabelaPreco = PGTO.CodTabelaPreco
WHERE PTP.CodPessoa = @CodPessoa
  AND CP.IndAtivo = 1
ORDER BY CP.Descricao;
