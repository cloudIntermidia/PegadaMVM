-- Tabela de preco PADRAO do PegadaMV (PRO_TABELA_PRECO_PADRAO_GET, usada por
-- CatalogoPageViewModel via ITabelaPrecoRepository.BuscarTabelaDePrecoPadrao): a tabela
-- vinculada a MARCA do vendedor (TBT_MARCA.CodTabelaPreco), ativa e vigente hoje. Usada no
-- Catalogo quando NAO ha atendimento aberto. Os parametros CodTabelaPreco / CodMarca aceitam
-- a sentinela menos-um pra nao filtrar por aquele campo.
SELECT
    TP.CodTabelaPreco,
    TP.Descricao
FROM TBT_TABELA_PRECO TP
INNER JOIN TBT_MARCA M ON TP.CodTabelaPreco = M.CodTabelaPreco
WHERE TP.IndAtivo = 1
  AND date(TP.InicioVigencia) <= date('now')
  AND date(TP.FinalVigencia) >= date('now')
  AND ('-1' = @CodTabelaPreco OR TP.CodTabelaPreco = @CodTabelaPreco)
  AND ('-1' = @CodMarca OR M.CodMarca = @CodMarca);
