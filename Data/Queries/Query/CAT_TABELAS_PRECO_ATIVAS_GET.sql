SELECT CodTabelaPreco, Descricao
FROM TBT_TABELA_PRECO
WHERE IndAtivo = 1
  AND date(InicioVigencia) <= date('now')
  AND date(FinalVigencia) >= date('now')
ORDER BY Descricao;
