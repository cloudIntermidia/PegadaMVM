-- Titulos (PRO_TITULO_GET e PRO_TITULO_ALL_GET do PegadaMV), na ordem de gravacao.
SELECT T.NumeroTitulo,
       T.Tipo,
       C.RazaoSocial AS Cliente,
       T.CodSituacaoTitulo,
       S.Descricao AS Situacao,
       T.DataEmissao,
       T.DataVencimento,
       T.DataPagamento,
       T.ValorAberto,
       T.ValorTotal,
       T.ValorPago,
       T.NumeroNF,
       T.CodPortador
  FROM TBT_TITULO T
       LEFT JOIN TBT_SITUACAO_TITULO S ON S.CodSituacaoTitulo = T.CodSituacaoTitulo
       LEFT JOIN TBT_CLIENTE C ON C.CodPessoaCliente = T.CodPessoaCliente
 WHERE 1 = 1
 {Acesso}
 {Filtros}
 ORDER BY T.rowid
